using Microsoft.EntityFrameworkCore;
using EmployeeLeaveManagement.Domain;
using EmployeeLeaveManagement.Repository;
using EmployeeLeaveManagement.Services.Factories;
using EmployeeLeaveManagement.Services.Helpers;
using Microsoft.AspNetCore.SignalR;
using EmployeeLeaveManagement.Services.Hubs;

namespace EmployeeLeaveManagement.Services;

public class VacationRequestService : IVacationRequestService
{
    private readonly AppDbContext _context;
    private readonly IVacationStrategyFactory _strategyFactory;
    private readonly IHubContext<VacationHub> _hubContext;

    public VacationRequestService(AppDbContext context, IVacationStrategyFactory strategyFactory, IHubContext<VacationHub> hubContext)
    {
        _context = context;
        _strategyFactory = strategyFactory;
        _hubContext = hubContext;
    }

    public async Task<(bool Success, string? Error)> AddVacationRequestAsync(
        int employeeId, int vacationTypeId, DateTime start, DateTime end, int companyId)
    {
        var employee = await _context.Employees.FindAsync(employeeId);
        if (employee == null || employee.CompanyId != companyId)
            return (false, "Employee not found.");

        var balance = await _context.EmployeeVacationBalances
            .Include(b => b.VacationType)
            .FirstOrDefaultAsync(b => b.EmployeeId == employeeId && b.VacationTypeId == vacationTypeId);

        if (balance == null)
            return (false, "This employee has no balance record for that vacation type.");

        var weekendDayNames = await _context.WeekendDays
            .Where(w => w.CompanyId == employee.CompanyId)
            .Select(w => w.DayName)
            .ToListAsync();
        var weekendDays = weekendDayNames.Select(d => Enum.Parse<DayOfWeek>(d)).ToHashSet();

        int daysRequested = VacationDateCalculator.CalculateWorkingDays(start, end, weekendDays);

        var strategy = _strategyFactory.GetStrategy(balance.VacationType.Name);
        var request = new VacationRequest
        {
            EmployeeId = employeeId,
            VacationTypeId = vacationTypeId,
            StartDate = start,
            EndDate = end,
            DaysRequested = daysRequested
        };

        var (isValid, error) = strategy.Validate(request, balance.Balance);
        if (!isValid)
            return (false, error);

        balance.Used += daysRequested;
        balance.Balance -= daysRequested;

        _context.VacationRequests.Add(request);
        await _context.SaveChangesAsync();

        await _hubContext.Clients.All.SendAsync("BalanceUpdated", new
        {
            employeeId,
            vacationTypeId,
            newBalance = balance.Balance,
            newUsed = balance.Used
        });

        await _hubContext.Clients.All.SendAsync("VacationRequestAdded", new
        {
            employeeId,
            vacationTypeName = balance.VacationType.Name,
            startDate = request.StartDate.ToShortDateString(),
            endDate = request.EndDate.ToShortDateString(),
            daysRequested = request.DaysRequested,
            requestedOn = request.CreatedAt.ToShortDateString()
        });

        return (true, null);
    }

    public async Task AddVacationTypeAsync(int companyId, string name, int defaultAllowance)
    {
        var vacationType = new VacationType
        {
            CompanyId = companyId,
            Name = name,
            DefaultAllowance = defaultAllowance
        };
        _context.VacationTypes.Add(vacationType);
        await _context.SaveChangesAsync();

        var employees = await _context.Employees
            .Where(e => e.CompanyId == companyId)
            .ToListAsync();

        foreach (var emp in employees)
        {
            _context.EmployeeVacationBalances.Add(new EmployeeVacationBalance
            {
                EmployeeId = emp.Id,
                VacationTypeId = vacationType.Id,
                Balance = defaultAllowance,
                Used = 0
            });
        }
        await _context.SaveChangesAsync();

        await _hubContext.Clients.All.SendAsync("VacationTypeAdded", new
        {
            id = vacationType.Id,
            name = vacationType.Name,
            defaultAllowance = vacationType.DefaultAllowance
        });
    }

    public async Task<List<VacationType>> GetAllVacationTypesAsync(int companyId) =>
        await _context.VacationTypes.Where(v => v.CompanyId == companyId).ToListAsync();

    public async Task<VacationType?> GetVacationTypeByIdAsync(int id) =>
        await _context.VacationTypes.FindAsync(id);

    public async Task UpdateVacationTypeAsync(int id, string name, int defaultAllowance)
    {
        var type = await _context.VacationTypes.FindAsync(id);
        if (type == null) return;

        type.Name = name;
        type.DefaultAllowance = defaultAllowance;
        await _context.SaveChangesAsync();

        await _hubContext.Clients.All.SendAsync("VacationTypeUpdated", new
        {
            id = type.Id,
            name = type.Name,
            defaultAllowance = type.DefaultAllowance
        });
    }

    public async Task<List<string>> GetWeekendDaysAsync(int companyId) =>
        await _context.WeekendDays.Where(w => w.CompanyId == companyId).Select(w => w.DayName).ToListAsync();

    public async Task UpdateWeekendDaysAsync(int companyId, List<string> dayNames)
    {
        var desired = dayNames.Distinct().ToHashSet();

        await using var transaction = await _context.Database
            .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        try
        {
            var existing = await _context.WeekendDays
                .Where(w => w.CompanyId == companyId)
                .ToListAsync();
            var existingNames = existing.Select(w => w.DayName).ToHashSet();

            var toRemove = existing.Where(w => !desired.Contains(w.DayName)).ToList();
            var toAdd = desired.Where(d => !existingNames.Contains(d))
                .Select(d => new WeekendDay { CompanyId = companyId, DayName = d })
                .ToList();

            if (toRemove.Count > 0) _context.WeekendDays.RemoveRange(toRemove);
            if (toAdd.Count > 0) _context.WeekendDays.AddRange(toAdd);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            await _hubContext.Clients.All.SendAsync("WeekendDaysUpdated", desired.ToList());
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
