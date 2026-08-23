using System.Text.Json;
using EmployeeLeaveManagement.Domain;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagement.Repository;

public static class DataSeeder
{
    public static async Task SeedAsync(AppDbContext context, string seedDataFolderPath)
    {
        // 0. Seed companies, each with its own nested VacationTypes and
        // WeekendDays. EF wires up CompanyId automatically from the graph
        // because Company.VacationTypes / Company.WeekendDays are real
        // navigation properties on the entity.
        var companiesPath = Path.Combine(seedDataFolderPath, "companies.json");
        if (File.Exists(companiesPath))
        {
            var jsonData = await File.ReadAllTextAsync(companiesPath);
            var items = JsonSerializer.Deserialize<List<Company>>(jsonData) ?? new();
            var existingSlugs = await context.Companies.Select(c => c.Slug).ToListAsync();
            var newItems = items.Where(i => !existingSlugs.Contains(i.Slug)).ToList();
            if (newItems.Any()) await context.Companies.AddRangeAsync(newItems);
            await context.SaveChangesAsync();
        }

        var companies = await context.Companies.OrderBy(c => c.Id).ToListAsync();
        if (!companies.Any())
        {
            throw new InvalidOperationException(
                "No companies found. Add at least one entry to companies.json.");
        }

        var skillsPath = Path.Combine(seedDataFolderPath, "skills.json");
        if (File.Exists(skillsPath))
        {
            var jsonData = await File.ReadAllTextAsync(skillsPath);
            var items = JsonSerializer.Deserialize<List<Skill>>(jsonData) ?? new();
            var existingNames = await context.Skills.Select(s => s.Name).ToListAsync();
            var newItems = items.Where(i => !existingNames.Contains(i.Name)).ToList();
            if (newItems.Any()) await context.Skills.AddRangeAsync(newItems);
        }

        var genderTypesPath = Path.Combine(seedDataFolderPath, "genderTypes.json");
        if (File.Exists(genderTypesPath))
        {
            var jsonData = await File.ReadAllTextAsync(genderTypesPath);
            var items = JsonSerializer.Deserialize<List<GenderType>>(jsonData) ?? new();
            var existingNames = await context.GenderTypes.Select(g => g.Name).ToListAsync();
            var newItems = items.Where(i => !existingNames.Contains(i.Name)).ToList();
            if (newItems.Any()) await context.GenderTypes.AddRangeAsync(newItems);
        }
        await context.SaveChangesAsync();

        // Employees: distribute round-robin across every seeded company, so
        // each employee belongs to exactly one company, and pulls vacation
        // balances only from that same company's vacation types.
        var employeesPath = Path.Combine(seedDataFolderPath, "employees.json");
        if (File.Exists(employeesPath))
        {
            var jsonData = await File.ReadAllTextAsync(employeesPath);
            var items = JsonSerializer.Deserialize<List<Employee>>(jsonData) ?? new();
            var existingEmails = await context.Employees.Select(e => e.Email).ToListAsync();
            var newItems = items.Where(i => !existingEmails.Contains(i.Email)).ToList();

            if (newItems.Any())
            {
                // Cache each company's vacation types so we don't re-query per employee.
                var vacationTypesByCompany = companies.ToDictionary(
                    c => c.Id,
                    c => context.VacationTypes.Where(v => v.CompanyId == c.Id).ToList());

                for (int i = 0; i < newItems.Count; i++)
                {
                    var employee = newItems[i];
                    var company = companies[i % companies.Count]; // round-robin assignment
                    employee.CompanyId = company.Id;

                    foreach (var type in vacationTypesByCompany[company.Id])
                    {
                        employee.VacationBalances.Add(new EmployeeVacationBalance
                        {
                            VacationTypeId = type.Id,
                            Balance = type.DefaultAllowance,
                            Used = 0
                        });
                    }
                }
                await context.Employees.AddRangeAsync(newItems);
            }
        }
        await context.SaveChangesAsync();

        // Sample vacation requests: for each company, book a couple of
        // requests against its own "Casual" type if one exists.
        if (!await context.VacationRequests.AnyAsync())
        {
            foreach (var company in companies)
            {
                var casualType = await context.VacationTypes
                    .FirstOrDefaultAsync(v => v.CompanyId == company.Id && v.Name == "Casual");
                if (casualType == null) continue;

                var companyEmployees = await context.Employees
                    .Where(e => e.CompanyId == company.Id)
                    .Take(3)
                    .ToListAsync();

                foreach (var emp in companyEmployees)
                {
                    var balance = await context.EmployeeVacationBalances
                        .FirstOrDefaultAsync(b => b.EmployeeId == emp.Id && b.VacationTypeId == casualType.Id);
                    if (balance != null && balance.Balance >= 2)
                    {
                        var start = DateTime.Today.AddDays(-10);
                        var end = start.AddDays(1);
                        context.VacationRequests.Add(new VacationRequest
                        {
                            EmployeeId = emp.Id,
                            VacationTypeId = casualType.Id,
                            StartDate = start,
                            EndDate = end,
                            DaysRequested = 2
                        });
                        balance.Used += 2;
                        balance.Balance -= 2;
                    }
                }
            }
        }

        if (context.ChangeTracker.HasChanges())
        {
            await context.SaveChangesAsync();
        }
    }
}