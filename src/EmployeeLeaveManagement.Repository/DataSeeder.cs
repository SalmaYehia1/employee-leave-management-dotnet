using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using EmployeeLeaveManagement.Domain;
using EmployeeLeaveManagement.Repository;

public static class DataSeeder
{
    public static async Task SeedAsync(
        AppDbContext context, 
        string seedFolder, 
        UserManager<ApplicationUser> userManager)
    {
        await context.Database.EnsureCreatedAsync();

        if (!Directory.Exists(seedFolder))
        {
            seedFolder = Path.Combine(Directory.GetCurrentDirectory(), "SeedData");
        }

        // 1. Seed Custom Roles
        if (!await context.Roles.AnyAsync())
        {
            context.Roles.AddRange(
                new Role { Name = "Admin" },
                new Role { Name = "Employee" }
            );
            await context.SaveChangesAsync();
        }

        var adminRole = await context.Roles.FirstOrDefaultAsync(r => r.Name == "Admin");
        var employeeRole = await context.Roles.FirstOrDefaultAsync(r => r.Name == "Employee");

        // 2. Seed GenderTypes
        if (!await context.GenderTypes.AnyAsync())
        {
            var path = Path.Combine(seedFolder, "genderTypes.json");
            if (File.Exists(path))
            {
                var json = await File.ReadAllTextAsync(path);
                var items = JsonSerializer.Deserialize<List<GenderType>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (items != null)
                {
                    context.GenderTypes.AddRange(items);
                    await context.SaveChangesAsync();
                }
            }
        }

        // 3. Seed Companies
        if (!await context.Companies.AnyAsync())
        {
            var path = Path.Combine(seedFolder, "companies.json");
            if (File.Exists(path))
            {
                var json = await File.ReadAllTextAsync(path);
                var items = JsonSerializer.Deserialize<List<Company>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (items != null)
                {
                    context.Companies.AddRange(items);
                    await context.SaveChangesAsync();
                }
            }
        }

        // 4. Seed Default Vacation Types if none exist
        if (!await context.VacationTypes.AnyAsync())
        {
            var firstCompanyId = await context.Companies.Select(c => c.Id).FirstOrDefaultAsync();
            if (firstCompanyId != 0)
            {
                context.VacationTypes.AddRange(
                    new VacationType { Name = "Annual", DefaultAllowance = 21, CompanyId = firstCompanyId },
                    new VacationType { Name = "Casual", DefaultAllowance = 7, CompanyId = firstCompanyId },
                    new VacationType { Name = "Sick", DefaultAllowance = 14, CompanyId = firstCompanyId }
                );
                await context.SaveChangesAsync();
            }
        }

        // 5. Seed Employees, ApplicationUsers, and Initial Balances
        if (!await context.Employees.AnyAsync())
        {
            var path = Path.Combine(seedFolder, "employees.json");
            if (File.Exists(path))
            {
                var json = await File.ReadAllTextAsync(path);
                var rawEmployees = JsonSerializer.Deserialize<List<JsonEmployeeDto>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (rawEmployees != null)
                {
                    var companies = await context.Companies.ToListAsync();
                    var vacationTypes = await context.VacationTypes.ToListAsync();

                    if (companies.Any() && employeeRole != null)
                    {
                        foreach (var (empData, index) in rawEmployees.Select((val, i) => (val, i)))
                        {
                            var assignedCompany = companies[index % companies.Count];

                            var employee = new Employee
                            {
                                FirstName = empData.FirstName,
                                MiddleName = empData.MiddleName,
                                LastName = empData.LastName,
                                Email = empData.Email,
                                GenderTypeId = empData.GenderTypeId,
                                Birthdate = DateTime.Parse(empData.Birthdate),
                                CompanyId = assignedCompany.Id
                            };

                            context.Employees.Add(employee);
                            await context.SaveChangesAsync();

                            // Initialize vacation balances for this employee based on company vacation types
                            var companyVacationTypes = vacationTypes.Where(vt => vt.CompanyId == assignedCompany.Id).ToList();
                            foreach (var vt in companyVacationTypes)
                            {
                                context.EmployeeVacationBalances.Add(new EmployeeVacationBalance
                                {
                                    EmployeeId = employee.Id,
                                    VacationTypeId = vt.Id,
                                    Balance = vt.DefaultAllowance,
                                    Used = 0
                                });
                            }
                            await context.SaveChangesAsync();

                            var user = new ApplicationUser
                            {
                                UserName = employee.Email,
                                Email = employee.Email,
                                EmailConfirmed = true,
                                CompanyId = assignedCompany.Id,
                                EmployeeId = employee.Id
                            };

                            var result = await userManager.CreateAsync(user, "Password123!");
                            if (result.Succeeded)
                            {
                                context.UserRoles.Add(new UserRole
                                {
                                    UserId = user.Id,
                                    RoleId = employeeRole.Id
                                });
                                await context.SaveChangesAsync();
                            }
                        }
                    }
                }
            }

            // 6. Seed Admin Account
            var adminCompanyId = await context.Companies.Select(c => c.Id).FirstOrDefaultAsync();
            var existingAdmin = await userManager.FindByEmailAsync("admin@company.com");
            if (adminCompanyId != 0 && existingAdmin == null && adminRole != null)
            {
                var adminUser = new ApplicationUser
                {
                    UserName = "admin@company.com",
                    Email = "admin@company.com",
                    EmailConfirmed = true,
                    CompanyId = adminCompanyId,
                    EmployeeId = null
                };

                var createAdminResult = await userManager.CreateAsync(adminUser, "Admin123!");
                if (createAdminResult.Succeeded)
                {
                    context.UserRoles.Add(new UserRole
                    {
                        UserId = adminUser.Id,
                        RoleId = adminRole.Id
                    });
                    await context.SaveChangesAsync();
                }
            }
        }
    }
}

public class JsonEmployeeDto
{
    public string FirstName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int GenderTypeId { get; set; }
    public string Birthdate { get; set; } = string.Empty;
}
