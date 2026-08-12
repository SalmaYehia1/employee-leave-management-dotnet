using EmployeeLeaveManagement.Domain.Strategies;
using EmployeeLeaveManagement.Services.Strategies;

namespace EmployeeLeaveManagement.Services.Factories;

public class VacationStrategyFactory : IVacationStrategyFactory
{
    public IVacationValidationStrategy GetStrategy(string vacationTypeName)
    {
        return vacationTypeName switch
        {
            "Schedule" => new ScheduleVacationValidationStrategy(),
            _ => new DefaultVacationValidationStrategy()
        };
    }
}
