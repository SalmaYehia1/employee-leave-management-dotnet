using EmployeeLeaveManagement.Domain;
using EmployeeLeaveManagement.Domain.Strategies;

namespace EmployeeLeaveManagement.Services.Strategies;

public class ScheduleVacationValidationStrategy : IVacationValidationStrategy
{
    public (bool, string?) Validate(VacationRequest request, int currentBalance)
    {
        if (request.DaysRequested > currentBalance)
            return (false, $"Requested {request.DaysRequested} days but only {currentBalance} remain.");

        if ((request.StartDate - DateTime.UtcNow).TotalDays < 7)
            return (false, "Schedule vacations require at least 7 days advance notice.");

        return (true, null);
    }
}
