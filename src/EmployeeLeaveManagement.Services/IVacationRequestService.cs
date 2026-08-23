using EmployeeLeaveManagement.Domain;

namespace EmployeeLeaveManagement.Services;

public interface IVacationRequestService
{
    Task<(bool Success, string? Error)> AddVacationRequestAsync(int employeeId, int vacationTypeId, DateTime start, DateTime end, int companyId);
    Task AddVacationTypeAsync(int companyId, string name, int defaultAllowance);
    Task<List<VacationType>> GetAllVacationTypesAsync(int companyId);
    Task<VacationType?> GetVacationTypeByIdAsync(int id);
    Task UpdateVacationTypeAsync(int id, string name, int defaultAllowance);
    Task<List<string>> GetWeekendDaysAsync(int branchId);
    Task UpdateWeekendDaysAsync(int branchId, List<string> dayNames);
    Task CreateYearlyBalancesAsync(int year);
}
