using EmployeeLeaveManagement.Domain;

namespace EmployeeLeaveManagement.Services;

public interface IEmployeeService
{
    Task<List<Employee>> GetAllAsync(int companyId);
    Task<Employee?> GetByIdAsync(int id, int companyId);
    Task<Employee> CreateEmployeeAsync(int companyId, string firstName, string middleName, string lastName, string? email, int genderTypeId, DateTime birthdate);
    Task UpdateAsync(Employee employee);
    Task<List<Employee>> SearchEmployeesAsync(string name, int companyId);
    Task<List<GenderType>> GetGenderTypesAsync();
    Task<(bool Success, bool ConcurrencyConflict)> UpdateEmployeeWithBalancesAsync(
        int id, int companyId, string firstName, string middleName, string lastName,
        string? email, int genderTypeId, DateTime birthdate, string employeeRowVersion,
        List<int> balanceIds, List<int> balances, List<int> useds, List<string> rowVersions);
}
