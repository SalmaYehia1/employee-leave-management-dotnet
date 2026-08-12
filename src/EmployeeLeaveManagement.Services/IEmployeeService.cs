using EmployeeLeaveManagement.Domain;

namespace EmployeeLeaveManagement.Services;

public interface IEmployeeService
{
    Task<List<Employee>> SearchEmployeesAsync(string name);
}