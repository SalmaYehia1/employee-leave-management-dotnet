using EmployeeLeaveManagement.Domain;
using EmployeeLeaveManagement.Domain.Strategies;

namespace EmployeeLeaveManagement.Services.Strategies;

public class ScheduleVacationValidationStrategy : IVacationValidationStrategy
{
    public (bool, string?) Validate(VacationRequest request, int currentBalance)
    {
        if (request.DaysRequested > currentBalance)
            return (false, $"Requested {request.DaysRequested} days but only {currentBalance} remain.");

        if (request.StartDate < DateTime.Today.AddDays(3))
            return (false, "Schedule leave requires at least 3 days advance notice.");

        return (true, null);
    }
}