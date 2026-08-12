using EmployeeLeaveManagement.Domain;
using EmployeeLeaveManagement.Repository;

namespace EmployeeLeaveManagement.Services;

public class EmployeeService : IEmployeeService
{
    private readonly IRepository _repository;

    public EmployeeService(IRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<Employee>> SearchEmployeesAsync(string name)
    {
        return await _repository.SearchEmployeesAsync(name);
    }
}