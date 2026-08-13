#!/usr/bin/env bash
set -e

echo "1/8 Fixing employee list partial (Edit link)..."
cat > src/app1/Views/Employee/_EmployeeListPartial.cshtml << 'EOF'
@model List<EmployeeLeaveManagement.Domain.Employee>

<ul id="employee-list-items">
@if (!Model.Any())
{
    <li><em>No employees found.</em></li>
}
@foreach (var emp in Model)
{
    <li>
        <a asp-action="Details" asp-route-id="@emp.Id">@emp.FullName</a> - @emp.Email
        &nbsp;|&nbsp;
        <a asp-action="Edit" asp-route-id="@emp.Id">Edit</a>
    </li>
}
</ul>
EOF

echo "2/8 Adding RowVersion to Employee entity..."
cat > src/EmployeeLeaveManagement.Domain/Entities/Employee.cs << 'EOF'
namespace EmployeeLeaveManagement.Domain;

public class Employee
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    public string MiddleName { get; set; } = string.Empty;

    public string? Email { get; set; } // optional
    public int GenderTypeId { get; set; }
    public GenderType GenderType { get; set; } = null!;
    public DateTime Birthdate { get; set; } // required

    public string FullName => $"{FirstName} {MiddleName} {LastName}"; // computed, not persisted

    // Used by EF Core to detect concurrent changes to employee-level fields
    public byte[] RowVersion { get; set; } = null!;

    public ICollection<EmployeeVacationBalance> VacationBalances { get; set; } = new List<EmployeeVacationBalance>();
    public ICollection<VacationRequest> VacationRequests { get; set; } = new List<VacationRequest>();
}
EOF

echo "3/8 Configuring Employee.RowVersion in AppDbContext..."
cat > src/EmployeeLeaveManagement.Repository/AppDbContext.cs << 'EOF'
using Microsoft.EntityFrameworkCore;
using EmployeeLeaveManagement.Domain;

namespace EmployeeLeaveManagement.Repository;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Employee> Employees { get; set; } = null!;
    public DbSet<GenderType> GenderTypes { get; set; } = null!;
    public DbSet<VacationType> VacationTypes { get; set; } = null!;
    public DbSet<EmployeeVacationBalance> EmployeeVacationBalances { get; set; } = null!;
    public DbSet<VacationRequest> VacationRequests { get; set; } = null!;
    public DbSet<Skill> Skills { get; set; } = null!;
    public DbSet<WeekendDay> WeekendDays { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<EmployeeVacationBalance>()
            .HasIndex(b => new { b.EmployeeId, b.VacationTypeId })
            .IsUnique();

        modelBuilder.Entity<EmployeeVacationBalance>()
            .Property(b => b.RowVersion)
            .IsRowVersion();

        modelBuilder.Entity<Employee>()
            .Property(e => e.RowVersion)
            .IsRowVersion();
    }
}
EOF

echo "4/8 Adding RowVersion to EditEmployeeDto..."
cat > src/app1/Dtos/EditEmployeeDto.cs << 'EOF'
using System.ComponentModel.DataAnnotations;

namespace app1.Dtos;

public class EditEmployeeDto
{
    public int Id { get; set; }

    [Required]
    public string FirstName { get; set; } = string.Empty;

    public string MiddleName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;

    [EmailAddress]
    public string? Email { get; set; }

    [Required]
    public int GenderTypeId { get; set; }

    [Required]
    public DateTime Birthdate { get; set; }

    // Employee-level concurrency token (base64 RowVersion)
    public string RowVersion { get; set; } = string.Empty;

    public List<int> BalanceIds { get; set; } = new();
    public List<int> Balances { get; set; } = new();
    public List<int> Useds { get; set; } = new();
    public List<string> RowVersions { get; set; } = new();
}
EOF

echo "5/8 Adding hidden RowVersion field to Edit.cshtml..."
cat > src/app1/Views/Employee/Edit.cshtml << 'EOF'
@model EmployeeLeaveManagement.Domain.Employee
@{
    var genderTypes = ViewData["GenderTypes"] as List<EmployeeLeaveManagement.Domain.GenderType>;
}
<h2>Edit Employee</h2>

@if (ViewData["ConcurrencyError"] != null)
{
    <div style="color:red;">@ViewData["ConcurrencyError"]</div>
}

<form method="post">
    <input type="hidden" name="id" value="@Model.Id" />
    <input type="hidden" name="rowVersion" value="@Convert.ToBase64String(Model.RowVersion)" />
    <label>First Name</label>
    <input type="text" name="firstName" value="@Model.FirstName" required /><br />
    <label>Middle Name</label>
    <input type="text" name="middleName" value="@Model.MiddleName" /><br />
    <label>Last Name</label>
    <input type="text" name="lastName" value="@Model.LastName" required /><br />
    <label>Email</label>
    <input type="email" name="email" value="@Model.Email" /><br />
    <label>Gender</label>
    <select name="genderTypeId">
        @foreach (var g in genderTypes!)
        {
            if (g.Id == Model.GenderTypeId)
            {
                <option value="@g.Id" selected>@g.Name</option>
            }
            else
            {
                <option value="@g.Id">@g.Name</option>
            }
        }
    </select><br />
    <label>Birthdate</label>
    <input type="date" name="birthdate" value="@Model.Birthdate.ToString("yyyy-MM-dd")" required /><br />
    <h3>Vacation Balances</h3>
    <table border="1">
        <tr>
            <th>Type</th>
            <th>Balance</th>
            <th>Used</th>
        </tr>
        @foreach (var b in Model.VacationBalances)
        {
            <tr>
                <td>
                    @b.VacationType.Name
                    <input type="hidden" name="balanceIds" value="@b.Id" />
                    <input type="hidden" name="rowVersions" value="@Convert.ToBase64String(b.RowVersion)" />
                </td>
                <td><input type="number" name="balances" value="@b.Balance" min="0" /></td>
                <td><input type="number" name="useds" value="@b.Used" min="0" /></td>
            </tr>
        }
    </table>
    <button type="submit">Save Changes</button>
</form>
<a asp-action="Details" asp-route-id="@Model.Id">Cancel</a>
EOF

echo "6/8 Updating IEmployeeService + EmployeeService (employee-level concurrency)..."
cat > src/EmployeeLeaveManagement.Services/IEmployeeService.cs << 'EOF'
using EmployeeLeaveManagement.Domain;

namespace EmployeeLeaveManagement.Services;

public interface IEmployeeService
{
    Task<List<Employee>> GetAllAsync();
    Task<Employee?> GetByIdAsync(int id);
    Task<Employee> CreateEmployeeAsync(string firstName, string middleName, string lastName, string? email, int genderTypeId, DateTime birthdate);
    Task UpdateAsync(Employee employee);
    Task<List<Employee>> SearchEmployeesAsync(string name);
    Task<List<GenderType>> GetGenderTypesAsync();
    Task<(bool Success, bool ConcurrencyConflict)> UpdateEmployeeWithBalancesAsync(
        int id, string firstName, string middleName, string lastName,
        string? email, int genderTypeId, DateTime birthdate, string employeeRowVersion,
        List<int> balanceIds, List<int> balances, List<int> useds, List<string> rowVersions);
}
EOF

cat > src/EmployeeLeaveManagement.Services/EmployeeService.cs << 'EOF'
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
        int id, string firstName, string middleName, string lastName,
        string? email, int genderTypeId, DateTime birthdate, string employeeRowVersion,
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

        // Employee-level concurrency check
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
EOF

echo "7/8 Updating EmployeeController to pass RowVersion..."
cat > src/app1/Controllers/EmployeeController.cs << 'EOF'
using Microsoft.AspNetCore.Mvc;
using EmployeeLeaveManagement.Services;
using app1.Dtos;

namespace app1.Controllers;

public class EmployeeController : Controller
{
    private readonly IEmployeeService _employeeService;

    public EmployeeController(IEmployeeService employeeService)
    {
        _employeeService = employeeService;
    }

    public async Task<IActionResult> Index(string? searchTerm)
    {
        var employees = string.IsNullOrWhiteSpace(searchTerm)
            ? await _employeeService.GetAllAsync()
            : await _employeeService.SearchEmployeesAsync(searchTerm);

        ViewData["SearchTerm"] = searchTerm;
        return View(employees);
    }

    public async Task<IActionResult> Search(string? searchTerm)
    {
        var employees = string.IsNullOrWhiteSpace(searchTerm)
            ? await _employeeService.GetAllAsync()
            : await _employeeService.SearchEmployeesAsync(searchTerm);

        return PartialView("_EmployeeListPartial", employees);
    }

    public async Task<IActionResult> Details(int id)
    {
        var employee = await _employeeService.GetByIdAsync(id);
        if (employee == null) return NotFound();
        return View(employee);
    }

    public async Task<IActionResult> Create()
    {
        ViewData["GenderTypes"] = await _employeeService.GetGenderTypesAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateEmployeeDto dto)
    {
        if (!ModelState.IsValid)
        {
            ViewData["GenderTypes"] = await _employeeService.GetGenderTypesAsync();
            return View(dto);
        }

        var employee = await _employeeService.CreateEmployeeAsync(
            dto.FirstName, dto.MiddleName, dto.LastName, dto.Email, dto.GenderTypeId, dto.Birthdate);

        return RedirectToAction("Details", new { id = employee.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var employee = await _employeeService.GetByIdAsync(id);
        if (employee == null) return NotFound();
        ViewData["GenderTypes"] = await _employeeService.GetGenderTypesAsync();
        return View(employee);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditEmployeeDto dto)
    {
        if (!ModelState.IsValid)
        {
            var invalidEmployee = await _employeeService.GetByIdAsync(dto.Id);
            ViewData["GenderTypes"] = await _employeeService.GetGenderTypesAsync();
            return View(invalidEmployee);
        }

        var (success, conflict) = await _employeeService.UpdateEmployeeWithBalancesAsync(
            dto.Id, dto.FirstName, dto.MiddleName, dto.LastName, dto.Email,
            dto.GenderTypeId, dto.Birthdate, dto.RowVersion, dto.BalanceIds, dto.Balances, dto.Useds, dto.RowVersions);

        if (!success)
        {
            if (conflict)
            {
                var freshEmployee = await _employeeService.GetByIdAsync(dto.Id);
                ViewData["GenderTypes"] = await _employeeService.GetGenderTypesAsync();
                ViewData["ConcurrencyError"] = "Someone else updated this employee while you were editing. Please review the current data below and try again.";
                return View(freshEmployee);
            }
            return NotFound();
        }

        return RedirectToAction("Details", new { id = dto.Id });
    }
}
EOF

echo "8/8 Fixing weekend-days update to be transactional and diff-based (no delete-all)..."
cat > src/EmployeeLeaveManagement.Services/VacationRequestService.cs << 'EOF'
using Microsoft.EntityFrameworkCore;
using EmployeeLeaveManagement.Domain;
using EmployeeLeaveManagement.Repository;
using EmployeeLeaveManagement.Services.Factories;
using EmployeeLeaveManagement.Services.Helpers;
using Microsoft.AspNetCore.SignalR;
using EmployeeLeaveManagement.Services.Hubs;

namespace EmployeeLeaveManagement.Services;

public class VacationRequestService : IVacationRequestService
{
    private readonly AppDbContext _context;
    private readonly IVacationStrategyFactory _strategyFactory;
    private readonly IHubContext<VacationHub> _hubContext;

    public VacationRequestService(AppDbContext context, IVacationStrategyFactory strategyFactory, IHubContext<VacationHub> hubContext)
    {
        _context = context;
        _strategyFactory = strategyFactory;
        _hubContext = hubContext;
    }

    public async Task<(bool Success, string? Error)> AddVacationRequestAsync(
        int employeeId, int vacationTypeId, DateTime start, DateTime end)
    {
        var balance = await _context.EmployeeVacationBalances
            .Include(b => b.VacationType)
            .FirstOrDefaultAsync(b => b.EmployeeId == employeeId && b.VacationTypeId == vacationTypeId);

        if (balance == null)
            return (false, "This employee has no balance record for that vacation type.");

        var weekendDayNames = await _context.WeekendDays.Select(w => w.DayName).ToListAsync();
        var weekendDays = weekendDayNames.Select(d => Enum.Parse<DayOfWeek>(d)).ToHashSet();

        int daysRequested = VacationDateCalculator.CalculateWorkingDays(start, end, weekendDays);

        var strategy = _strategyFactory.GetStrategy(balance.VacationType.Name);
        var request = new VacationRequest
        {
            EmployeeId = employeeId,
            VacationTypeId = vacationTypeId,
            StartDate = start,
            EndDate = end,
            DaysRequested = daysRequested
        };

        var (isValid, error) = strategy.Validate(request, balance.Balance);
        if (!isValid)
            return (false, error);

        balance.Used += daysRequested;
        balance.Balance -= daysRequested;

        _context.VacationRequests.Add(request);
        await _context.SaveChangesAsync();

        await _hubContext.Clients.All.SendAsync("BalanceUpdated", new
        {
            employeeId,
            vacationTypeId,
            newBalance = balance.Balance,
            newUsed = balance.Used
        });

        await _hubContext.Clients.All.SendAsync("VacationRequestAdded", new
        {
            employeeId,
            vacationTypeName = balance.VacationType.Name,
            startDate = request.StartDate.ToShortDateString(),
            endDate = request.EndDate.ToShortDateString(),
            daysRequested = request.DaysRequested,
            requestedOn = request.CreatedAt.ToShortDateString()
        });

        return (true, null);
    }

    public async Task AddVacationTypeAsync(string name, int defaultAllowance)
    {
        var vacationType = new VacationType
        {
            Name = name,
            DefaultAllowance = defaultAllowance
        };
        _context.VacationTypes.Add(vacationType);
        await _context.SaveChangesAsync();

        var employees = await _context.Employees.ToListAsync();
        foreach (var emp in employees)
        {
            _context.EmployeeVacationBalances.Add(new EmployeeVacationBalance
            {
                EmployeeId = emp.Id,
                VacationTypeId = vacationType.Id,
                Balance = defaultAllowance,
                Used = 0
            });
        }
        await _context.SaveChangesAsync();

        await _hubContext.Clients.All.SendAsync("VacationTypeAdded", new
        {
            id = vacationType.Id,
            name = vacationType.Name,
            defaultAllowance = vacationType.DefaultAllowance
        });
    }

    public async Task<List<VacationType>> GetAllVacationTypesAsync() =>
        await _context.VacationTypes.ToListAsync();

    public async Task<VacationType?> GetVacationTypeByIdAsync(int id) =>
        await _context.VacationTypes.FindAsync(id);

    public async Task UpdateVacationTypeAsync(int id, string name, int defaultAllowance)
    {
        var type = await _context.VacationTypes.FindAsync(id);
        if (type == null) return;

        type.Name = name;
        type.DefaultAllowance = defaultAllowance;
        await _context.SaveChangesAsync();
    }

    public async Task<List<string>> GetWeekendDaysAsync() =>
        await _context.WeekendDays.Select(w => w.DayName).ToListAsync();

    // Diff-based update instead of delete-all-then-reinsert:
    // - No window where the table is briefly empty (which would break any
    //   concurrent AddVacationRequestAsync call reading weekend days).
    // - Wrapped in a Serializable transaction so two admins saving settings
    //   at the same time (possibly on different app instances) can't interleave
    //   and produce a corrupted mixed result; one will retry-safe fail and can resubmit.
    public async Task UpdateWeekendDaysAsync(List<string> dayNames)
    {
        var desired = dayNames.Distinct().ToHashSet();

        await using var transaction = await _context.Database
            .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        try
        {
            var existing = await _context.WeekendDays.ToListAsync();
            var existingNames = existing.Select(w => w.DayName).ToHashSet();

            var toRemove = existing.Where(w => !desired.Contains(w.DayName)).ToList();
            var toAdd = desired.Where(d => !existingNames.Contains(d))
                .Select(d => new WeekendDay { DayName = d })
                .ToList();

            if (toRemove.Count > 0) _context.WeekendDays.RemoveRange(toRemove);
            if (toAdd.Count > 0) _context.WeekendDays.AddRange(toAdd);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}
EOF

echo "All files written."
