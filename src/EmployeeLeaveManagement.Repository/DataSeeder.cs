using System.Text.Json;
using EmployeeLeaveManagement.Domain;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagement.Repository;

public static class DataSeeder
{
    public static async Task SeedAsync(AppDbContext context, string seedDataFolderPath)
    {
        // 1. Seed Skills
        var skillsPath = Path.Combine(seedDataFolderPath, "skills.json");
        if (File.Exists(skillsPath))
        {
            var jsonData = await File.ReadAllTextAsync(skillsPath);
            var items = JsonSerializer.Deserialize<List<Skill>>(jsonData) ?? new();
            var existingNames = await context.Skills.Select(s => s.Name).ToListAsync();
            var newItems = items.Where(i => !existingNames.Contains(i.Name)).ToList();
            if (newItems.Any()) await context.Skills.AddRangeAsync(newItems);
        }

        // 2. Seed Vacation Types
        var vacationTypesPath = Path.Combine(seedDataFolderPath, "vacationTypes.json");
        if (File.Exists(vacationTypesPath))
        {
            var jsonData = await File.ReadAllTextAsync(vacationTypesPath);
            var items = JsonSerializer.Deserialize<List<VacationType>>(jsonData) ?? new();
            var existingNames = await context.VacationTypes.Select(v => v.Name).ToListAsync();
            var newItems = items.Where(i => !existingNames.Contains(i.Name)).ToList();
            if (newItems.Any()) await context.VacationTypes.AddRangeAsync(newItems);
        }
        await context.SaveChangesAsync();

        // 3. Seed Gender Types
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

        // 4. Seed Employees
        var employeesPath = Path.Combine(seedDataFolderPath, "employees.json");
        if (File.Exists(employeesPath))
        {
            var jsonData = await File.ReadAllTextAsync(employeesPath);
            var items = JsonSerializer.Deserialize<List<Employee>>(jsonData) ?? new();
            var existingEmails = await context.Employees.Select(e => e.Email).ToListAsync();
            var newItems = items.Where(i => !existingEmails.Contains(i.Email)).ToList();

            if (newItems.Any())
            {
                var vacationTypes = await context.VacationTypes.ToListAsync();
                foreach (var employee in newItems)
                {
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

        if (context.ChangeTracker.HasChanges())
        {
            await context.SaveChangesAsync();
        }
    }
}
