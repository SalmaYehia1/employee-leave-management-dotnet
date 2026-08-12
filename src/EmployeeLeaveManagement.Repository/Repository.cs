using EmployeeLeaveManagement.Domain;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagement.Repository;

public class Repository : IRepository
{
    private readonly AppDbContext _context;

    public Repository(AppDbContext context)
    {
        _context = context;
    }
//searching by name in the middle , first , last 
 public async Task<List<Employee>> SearchEmployeesAsync(string name)
{
    return await _context.Employees
        .Where(e =>
            e.FirstName.Contains(name) ||
            e.MiddleName.Contains(name) ||
            e.LastName.Contains(name))
        .ToListAsync();
}
}