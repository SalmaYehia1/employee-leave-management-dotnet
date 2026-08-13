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

    public async Task<Employee> CreateEmployeeAsync(string firstName, string middleName, string lastName, string? email, int genderTypeId, DateTime birthdate)
    {
        var employee = new Employee
        {
            FirstName = firstName,
            MiddleName = middleName,
            LastName = lastName,
            Email = email,
            GenderTypeId = genderTypeId,
            Birthdate = birthdate
        };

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

        await _hubContext.Clients.All.SendAsync("EmployeeCreated", new
        {
            id = employee.Id,
            fullName = $"{employee.FirstName} {employee.MiddleName} {employee.LastName}",
            email = employee.Email
        });

        return employee;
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

        var searchLower = name.Trim().ToLower();
        var terms = searchLower.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var query = _context.Employees
            .Include(e => e.VacationBalances)
            .AsQueryable();

        foreach (var term in terms)
        {
            query = query.Where(e =>
                e.FirstName.Contains(term)
                || e.MiddleName.Contains(term)
                || e.LastName.Contains(term));
        }

        var matches = await query.ToListAsync();

        // Rank results so the best matches float to the top, like a real search box
        return matches
            .Select(e => new { Employee = e, Score = ScoreMatch(e, searchLower) })
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Employee.FirstName)
            .Select(x => x.Employee)
            .ToList();
    }

    private static int ScoreMatch(Employee e, string searchLower)
    {
        var fullName = $"{e.FirstName} {e.MiddleName} {e.LastName}".ToLower().Trim();

        if (fullName == searchLower) return 100;                 // exact full name match
        if (fullName.StartsWith(searchLower)) return 80;          // name starts with search
        if (fullName.Contains(searchLower)) return 60;            // search appears as a whole phrase
        if (e.FirstName.ToLower().StartsWith(searchLower)
            || e.LastName.ToLower().StartsWith(searchLower)) return 50; // one field starts with it
        return 40;                                                 // matched, but weaker relevance
    }

    public async Task<List<GenderType>> GetGenderTypesAsync() =>
        await _context.GenderTypes.ToListAsync();

    public async Task<(bool Success, bool ConcurrencyConflict)> UpdateEmployeeWithBalancesAsync(
        int id, string firstName, string middleName, string lastName,
        string? email, int genderTypeId, DateTime birthdate,
        List<int> balanceIds, List<int> balances, List<int> useds, List<string> rowVersions)
    {
        var employee = await _context.Employees
            .Include(e => e.VacationBalances)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (employee == null) return (false, false);

        employee.FirstName = firstName;
        employee.MiddleName = middleName;
        employee.LastName = lastName;
        employee.Email = email;
        employee.GenderTypeId = genderTypeId;
        employee.Birthdate = birthdate;

        for (int i = 0; i < balanceIds.Count; i++)
        {
            var balance = employee.VacationBalances.FirstOrDefault(b => b.Id == balanceIds[i]);
            if (balance == null) continue;

            balance.Balance = balances[i];
            balance.Used = useds[i];

            if (i < rowVersions.Count)
            {
                _context.Entry(balance).Property(b => b.RowVersion).OriginalValue =
                    Convert.FromBase64String(rowVersions[i]);
            }
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return (false, true);
        }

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
        return (true, false);
    }
}
