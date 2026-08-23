using System.Text.Json;
using EmployeeLeaveManagement.Domain;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagement.Repository;

public static class DataSeeder
{
    public static async Task SeedAsync(AppDbContext context, string seedDataFolderPath)
    {
        // 0. Ensure a default company exists — every seeded record below
        // will belong to this company.
        var defaultCompany = await context.Companies.FirstOrDefaultAsync(c => c.Name == "Demo Company");
        if (defaultCompany == null)
        {
            defaultCompany = new Company { Name = "Demo Company", Slug = "demo-company" };
            context.Companies.Add(defaultCompany);
            await context.SaveChangesAsync();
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

        var vacationTypesPath = Path.Combine(seedDataFolderPath, "vacationTypes.json");
        if (File.Exists(vacationTypesPath))
        {
            var jsonData = await File.ReadAllTextAsync(vacationTypesPath);
            var items = JsonSerializer.Deserialize<List<VacationType>>(jsonData) ?? new();
            var existingNames = await context.VacationTypes.Select(v => v.Name).ToListAsync();
            var newItems = items.Where(i => !existingNames.Contains(i.Name)).ToList();
            foreach (var item in newItems)
            {
                item.CompanyId = defaultCompany.Id;
            }
            if (newItems.Any()) await context.VacationTypes.AddRangeAsync(newItems);
        }
        await context.SaveChangesAsync();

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

        var weekendDaysPath = Path.Combine(seedDataFolderPath, "weekendDays.json");
        if (File.Exists(weekendDaysPath))
        {
            var jsonData = await File.ReadAllTextAsync(weekendDaysPath);
            var items = JsonSerializer.Deserialize<List<WeekendDay>>(jsonData) ?? new();
            var existingNames = await context.WeekendDays.Select(w => w.DayName).ToListAsync();
            var newItems = items.Where(i => !existingNames.Contains(i.DayName)).ToList();
            foreach (var item in newItems)
            {
                item.CompanyId = defaultCompany.Id;
            }
            if (newItems.Any()) await context.WeekendDays.AddRangeAsync(newItems);
        }
        await context.SaveChangesAsync();

        var employeesPath = Path.Combine(seedDataFolderPath, "employees.json");
        if (File.Exists(employeesPath))
        {
            var jsonData = await File.ReadAllTextAsync(employeesPath);
            var items = JsonSerializer.Deserialize<List<Employee>>(jsonData) ?? new();
            var existingEmails = await context.Employees.Select(e => e.Email).ToListAsync();
            var newItems = items.Where(i => !existingEmails.Contains(i.Email)).ToList();

            if (newItems.Any())
            {
                var vacationTypes = await context.VacationTypes
                    .Where(v => v.CompanyId == defaultCompany.Id)
                    .ToListAsync();

                foreach (var employee in newItems)
                {
                    employee.CompanyId = defaultCompany.Id;

                    foreach (var type in vacationTypes)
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

        if (!await context.VacationRequests.AnyAsync())
        {
            var sampleEmployees = await context.Employees.Take(5).ToListAsync();
            var casualType = await context.VacationTypes.FirstOrDefaultAsync(v => v.Name == "Casual");
            if (casualType != null)
            {
                foreach (var emp in sampleEmployees)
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
