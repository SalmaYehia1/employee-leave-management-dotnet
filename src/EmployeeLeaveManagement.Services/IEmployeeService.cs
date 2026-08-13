using EmployeeLeaveManagement.Domain;

namespace EmployeeLeaveManagement.Services;

public interface IEmployeeService
{
    Task<List<Employee>> GetAllAsync();
    Task<Employee?> GetByIdAsync(int id);
    Task CreateAsync(Employee employee);
    Task UpdateAsync(Employee employee);
    Task<List<Employee>> SearchEmployeesAsync(string name); 
}