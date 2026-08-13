using EmployeeLeaveManagement.Domain;

namespace EmployeeLeaveManagement.Services;

public interface IEmployeeService
{
    Task<List<Employee>> GetAllAsync();
    Task<Employee?> GetByIdAsync(int id);
    Task CreateAsync(Employee employee);
    Task UpdateAsync(Employee employee);
    Task<List<Employee>> SearchEmployeesAsync(string name);
    Task<List<GenderType>> GetGenderTypesAsync();
    Task<bool> UpdateEmployeeWithBalancesAsync(
        int id, string firstName, string middleName, string lastName,
        string? email, int genderTypeId, DateTime birthdate,
        List<int> balanceIds, List<int> balances, List<int> useds);
}
