using EmployeeLeaveManagement.Domain;
using EmployeeLeaveManagement.Domain.Strategies;

namespace EmployeeLeaveManagement.Services.Strategies;

public class DefaultVacationValidationStrategy : IVacationValidationStrategy
{
    public (bool, string?) Validate(VacationRequest request, int currentBalance)
    {
        if (request.DaysRequested > currentBalance)
            return (false, $"Requested {request.DaysRequested} days but only {currentBalance} remain.");
        return (true, null);
    }
}
