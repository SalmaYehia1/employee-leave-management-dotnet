namespace EmployeeLeaveManagement.Domain.Strategies;

public interface IVacationValidationStrategy
{
    (bool IsValid, string? ErrorMessage) Validate(VacationRequest request, int currentBalance);
}
