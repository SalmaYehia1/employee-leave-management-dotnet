using EmployeeLeaveManagement.Domain.Strategies;

namespace EmployeeLeaveManagement.Services.Factories;

public interface IVacationStrategyFactory
{
    IVacationValidationStrategy GetStrategy(string vacationTypeName);
}
