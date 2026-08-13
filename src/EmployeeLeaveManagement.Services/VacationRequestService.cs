using EmployeeLeaveManagement.Domain;
using EmployeeLeaveManagement.Repository;
using EmployeeLeaveManagement.Services.Factories;
using EmployeeLeaveManagement.Services.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace EmployeeLeaveManagement.Services;

public class VacationRequestService : IVacationRequestService
{
    private readonly AppDbContext _context;
    private readonly IVacationStrategyFactory _strategyFactory;
    private readonly HashSet<DayOfWeek> _weekendDays;

    public VacationRequestService(AppDbContext context, IVacationStrategyFactory strategyFactory, IConfiguration configuration)
    {
        _context = context;
        _strategyFactory = strategyFactory;

        var configuredDays = configuration.GetSection("WeekendDays").Get<string[]>() ?? new[] { "Friday", "Saturday" };
        _weekendDays = configuredDays.Select(d => Enum.Parse<DayOfWeek>(d)).ToHashSet();
    }

    public async Task<(bool Success, string? Error)> AddVacationRequestAsync(
        int employeeId, int vacationTypeId, DateTime start, DateTime end)
    {
        var balance = await _context.EmployeeVacationBalances
            .Include(b => b.VacationType)
            .FirstOrDefaultAsync(b => b.EmployeeId == employeeId && b.VacationTypeId == vacationTypeId);

        if (balance == null)
            return (false, "This employee has no balance record for that vacation type.");

        int daysRequested = VacationDateCalculator.CalculateWorkingDays(start, end, _weekendDays);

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

        return (true, null);
    }
}
