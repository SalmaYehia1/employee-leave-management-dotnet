using EmployeeLeaveManagement.Domain;

namespace EmployeeLeaveManagement.Services;

public interface IVacationRequestService
{
    Task<(bool Success, string? Error)> AddVacationRequestAsync(int employeeId, int vacationTypeId, DateTime start, DateTime end);
}