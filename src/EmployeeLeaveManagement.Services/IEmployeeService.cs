using EmployeeLeaveManagement.Domain;

namespace EmployeeLeaveManagement.Services;

public interface IEmployeeService
{
    Task<List<Employee>> GetAllAsync();
    Task<Employee?> GetByIdAsync(int id);
    Task<Employee> CreateEmployeeAsync(int companyId, string firstName, string middleName, string lastName, string? email, int genderTypeId, DateTime birthdate);
    Task UpdateAsync(Employee employee);
    Task<List<Employee>> SearchEmployeesAsync(string name);
    Task<List<GenderType>> GetGenderTypesAsync();
    Task<(bool Success, bool ConcurrencyConflict)> UpdateEmployeeWithBalancesAsync(
        int id, string firstName, string middleName, string lastName,
        string? email, int genderTypeId, DateTime birthdate, string employeeRowVersion,
        List<int> balanceIds, List<int> balances, List<int> useds, List<string> rowVersions);
}
