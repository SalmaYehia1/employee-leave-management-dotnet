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

    public async Task<List<Employee>> GetAllAsync(int companyId)
    {
        var currentYear = DateTime.UtcNow.Year;
        return await _context.Employees
            .Where(e => e.CompanyId == companyId)
            .Include(e => e.VacationBalances.Where(b => b.Year == currentYear))
            .ToListAsync();
    }

    public async Task<Employee?> GetByIdAsync(int id, int companyId)
    {
        var currentYear = DateTime.UtcNow.Year;
        return await _context.Employees
            .Where(e => e.CompanyId == companyId)
            .Include(e => e.VacationBalances.Where(b => b.Year == currentYear))
                .ThenInclude(b => b.VacationType)
            .Include(e => e.VacationRequests)
                .ThenInclude(r => r.VacationType)
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<Employee> CreateEmployeeAsync(int companyId, string firstName, string middleName, string lastName, string? email, int genderTypeId, DateTime birthdate)
    {
        var employee = new Employee
        {
            CompanyId = companyId,
            FirstName = firstName,
            MiddleName = middleName,
            LastName = lastName,
            Email = email,
            GenderTypeId = genderTypeId,
            Birthdate = birthdate
        };

        var vacationTypes = await _context.VacationTypes
            .Where(v => v.CompanyId == companyId)
            .ToListAsync();

        var currentYear = DateTime.Now.Year;

        foreach (var type in vacationTypes)
        {
            employee.VacationBalances.Add(new EmployeeVacationBalance
            {
                VacationTypeId = type.Id,
                Year = currentYear,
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

    public async Task<List<Employee>> SearchEmployeesAsync(string name, int companyId)
    {
        var currentYear = DateTime.UtcNow.Year;
        var baseQuery = _context.Employees
            .Where(e => e.CompanyId == companyId)
            .Include(e => e.VacationBalances.Where(b => b.Year == currentYear))
            .AsQueryable();

        if (string.IsNullOrWhiteSpace(name))
            return await baseQuery.ToListAsync();

        var searchLower = name.Trim().ToLower();
        var terms = searchLower.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var query = baseQuery;
        foreach (var term in terms)
        {
            query = query.Where(e =>
                e.FirstName.Contains(term)
                || e.MiddleName.Contains(term)
                || e.LastName.Contains(term));
        }

        var matches = await query.ToListAsync();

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

        if (fullName == searchLower) return 100;
        if (fullName.StartsWith(searchLower)) return 80;
        if (fullName.Contains(searchLower)) return 60;
        if (e.FirstName.ToLower().StartsWith(searchLower)
            || e.LastName.ToLower().StartsWith(searchLower)) return 50;
        return 40;
    }

    public async Task<List<GenderType>> GetGenderTypesAsync() =>
        await _context.GenderTypes.ToListAsync();

    public async Task<(bool Success, bool ConcurrencyConflict)> UpdateEmployeeWithBalancesAsync(
        int id, int companyId, string firstName, string middleName, string lastName,
        string? email, int genderTypeId, DateTime birthdate, string employeeRowVersion,
        List<int> balanceIds, List<int> balances, List<int> useds, List<string> rowVersions)
    {
        var currentYear = DateTime.UtcNow.Year;
        var employee = await _context.Employees
            .Where(e => e.CompanyId == companyId)
            .Include(e => e.VacationBalances.Where(b => b.Year == currentYear))
            .FirstOrDefaultAsync(e => e.Id == id);

        if (employee == null) return (false, false);

        employee.FirstName = firstName;
        employee.MiddleName = middleName;
        employee.LastName = lastName;
        employee.Email = email;
        employee.GenderTypeId = genderTypeId;
        employee.Birthdate = birthdate;

        if (!string.IsNullOrEmpty(employeeRowVersion))
        {
            _context.Entry(employee).Property(e => e.RowVersion).OriginalValue =
                Convert.FromBase64String(employeeRowVersion);
        }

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
