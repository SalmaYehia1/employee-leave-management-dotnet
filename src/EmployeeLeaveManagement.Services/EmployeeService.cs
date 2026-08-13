using EmployeeLeaveManagement.Domain;
using EmployeeLeaveManagement.Repository;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using EmployeeLeaveManagement.Services.Hubs;

namespace EmployeeLeaveManagement.Services;

public class EmployeeService : IEmployeeService
{
    private readonly AppDbContext _context;
    private readonly IHubContext<VacationHub> _hubContext;

    public EmployeeService(AppDbContext context, IHubContext<VacationHub> hubContext)
    {
        _context = context;
        _hubContext = hubContext;
    }

    public async Task<List<Employee>> GetAllAsync() =>
        await _context.Employees.Include(e => e.VacationBalances).ToListAsync();

    public async Task<Employee?> GetByIdAsync(int id) =>
        await _context.Employees
            .Include(e => e.VacationBalances)
                .ThenInclude(b => b.VacationType)
            .Include(e => e.VacationRequests)
                .ThenInclude(r => r.VacationType)
            .FirstOrDefaultAsync(e => e.Id == id);

    public async Task CreateAsync(Employee employee)
    {
        var vacationTypes = await _context.VacationTypes.ToListAsync();
        foreach (var type in vacationTypes)
        {
            employee.VacationBalances.Add(new EmployeeVacationBalance
            {
                VacationTypeId = type.Id,
                Balance = type.DefaultAllowance,
                Used = 0
            });
        }
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Employee employee)
    {
        _context.Employees.Update(employee);
        await _context.SaveChangesAsync();
    }

    public async Task<List<Employee>> SearchEmployeesAsync(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return await GetAllAsync();

        return await _context.Employees
            .Include(e => e.VacationBalances)
            .Where(e => e.FirstName.Contains(name)
                     || e.MiddleName.Contains(name)
                     || e.LastName.Contains(name))
            .ToListAsync();
    }

    public async Task<List<GenderType>> GetGenderTypesAsync() =>
        await _context.GenderTypes.ToListAsync();

    public async Task<bool> UpdateEmployeeWithBalancesAsync(
        int id, string firstName, string middleName, string lastName,
        string? email, int genderTypeId, DateTime birthdate,
        List<int> balanceIds, List<int> balances, List<int> useds)
    {
        var employee = await _context.Employees
            .Include(e => e.VacationBalances)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (employee == null) return false;

        employee.FirstName = firstName;
        employee.MiddleName = middleName;
        employee.LastName = lastName;
        employee.Email = email;
        employee.GenderTypeId = genderTypeId;
        employee.Birthdate = birthdate;

        for (int i = 0; i < balanceIds.Count; i++)
        {
            var balance = employee.VacationBalances.FirstOrDefault(b => b.Id == balanceIds[i]);
            if (balance != null)
            {
                balance.Balance = balances[i];
                balance.Used = useds[i];
            }
        }

        await _context.SaveChangesAsync();

        await _hubContext.Clients.All.SendAsync("EmployeeUpdated", new
        {
            employeeId = id,
            firstName,
            middleName,
            lastName,
            email,
            birthdate
        });

        foreach (var b in employee.VacationBalances)
        {
            await _hubContext.Clients.All.SendAsync("BalanceUpdated", new
            {
                employeeId = id,
                vacationTypeId = b.VacationTypeId,
                newBalance = b.Balance,
                newUsed = b.Used
            });
        }
        return true;
    }
}
