using EmployeeLeaveManagement.Domain;
using EmployeeLeaveManagement.Repository;
using EmployeeLeaveManagement.Services.Factories;
using EmployeeLeaveManagement.Services.Helpers;
using Microsoft.EntityFrameworkCore;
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
        int employeeId, int vacationTypeId, DateTime start, DateTime end)
    {
        var balance = await _context.EmployeeVacationBalances
            .Include(b => b.VacationType)
            .FirstOrDefaultAsync(b => b.EmployeeId == employeeId && b.VacationTypeId == vacationTypeId);

        if (balance == null)
            return (false, "This employee has no balance record for that vacation type.");

        var weekendDayNames = await _context.WeekendDays.Select(w => w.DayName).ToListAsync();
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

        return (true, null);
    }

    public async Task AddVacationTypeAsync(string name, int defaultAllowance)
    {
        var vacationType = new VacationType
        {
            Name = name,
            DefaultAllowance = defaultAllowance
        };
        _context.VacationTypes.Add(vacationType);
        await _context.SaveChangesAsync();

        var employees = await _context.Employees.ToListAsync();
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
    }

    public async Task<List<VacationType>> GetAllVacationTypesAsync() =>
        await _context.VacationTypes.ToListAsync();

    public async Task<VacationType?> GetVacationTypeByIdAsync(int id) =>
        await _context.VacationTypes.FindAsync(id);

    public async Task UpdateVacationTypeAsync(int id, string name, int defaultAllowance)
    {
        var type = await _context.VacationTypes.FindAsync(id);
        if (type == null) return;

        type.Name = name;
        type.DefaultAllowance = defaultAllowance;
        await _context.SaveChangesAsync();
    }

    public async Task<List<string>> GetWeekendDaysAsync() =>
        await _context.WeekendDays.Select(w => w.DayName).ToListAsync();

    public async Task UpdateWeekendDaysAsync(List<string> dayNames)
    {
        var existing = await _context.WeekendDays.ToListAsync();
        _context.WeekendDays.RemoveRange(existing);

        foreach (var day in dayNames)
        {
            _context.WeekendDays.Add(new WeekendDay { DayName = day });
        }
        await _context.SaveChangesAsync();
    }
}
