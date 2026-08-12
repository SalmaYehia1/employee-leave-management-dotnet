using EmployeeLeaveManagement.Domain;

namespace EmployeeLeaveManagement.Repository;

public interface IRepository
{
    Task<List<Employee>> SearchEmployeesAsync(string name);
}