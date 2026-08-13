using EmployeeLeaveManagement.Domain;

namespace EmployeeLeaveManagement.Services;

public interface IVacationRequestService
{
    Task<(bool Success, string? Error)> AddVacationRequestAsync(int employeeId, int vacationTypeId, DateTime start, DateTime end);
    Task AddVacationTypeAsync(string name, int defaultAllowance);
    Task<List<VacationType>> GetAllVacationTypesAsync();
    Task<VacationType?> GetVacationTypeByIdAsync(int id);
    Task UpdateVacationTypeAsync(int id, string name, int defaultAllowance);
    Task<List<string>> GetWeekendDaysAsync();
    Task UpdateWeekendDaysAsync(List<string> dayNames);
}
