using System.Text.Json;
using EmployeeLeaveManagement.Domain;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeaveManagement.Repository;

public static class DataSeeder
{
    public static async Task SeedAsync(AppDbContext context, string seedDataFolderPath)
    {
        // 1. Seed Skills
        if (!await context.Skills.AnyAsync())
        {
            var filePath = Path.Combine(seedDataFolderPath, "skills.json");
            if (File.Exists(filePath))
            {
                var jsonData = await File.ReadAllTextAsync(filePath);
                var items = JsonSerializer.Deserialize<List<Skill>>(jsonData);
                if (items != null) await context.Skills.AddRangeAsync(items);
            }
        }

        // 2. Seed Vacation Types
        if (!await context.VacationTypes.AnyAsync())
        {
            var filePath = Path.Combine(seedDataFolderPath, "vacationTypes.json");
            if (File.Exists(filePath))
            {
                var jsonData = await File.ReadAllTextAsync(filePath);
                var items = JsonSerializer.Deserialize<List<VacationType>>(jsonData);
                if (items != null) await context.VacationTypes.AddRangeAsync(items);
            }
        }

        // 3. Seed Gender Types
        if (!await context.GenderTypes.AnyAsync())
        {
            var filePath = Path.Combine(seedDataFolderPath, "genderTypes.json");
            if (File.Exists(filePath))
            {
                var jsonData = await File.ReadAllTextAsync(filePath);
                var items = JsonSerializer.Deserialize<List<GenderType>>(jsonData);
                if (items != null) await context.GenderTypes.AddRangeAsync(items);
            }
        }

        if (context.ChangeTracker.HasChanges())
        {
            await context.SaveChangesAsync();
        }
    }
}