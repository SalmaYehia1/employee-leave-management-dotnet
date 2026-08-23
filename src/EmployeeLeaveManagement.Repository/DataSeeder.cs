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
            context.GenderTypes.AddRange(
                new GenderType { Name = "Male" },
                new GenderType { Name = "Female" }
            );
            await context.SaveChangesAsync();
        }

        // 3. Seed Companies, Vacation Types, and Weekend Days
        if (!await context.Companies.AnyAsync())
        {
            var companiesData = new[]
            {
                new {
                    Name = "Nile Software Solutions",
                    Slug = "nile-software-solutions",
                    VacationTypes = new[] { new { Name = "Casual", Allowance = 7 }, new { Name = "Schedule", Allowance = 14 } },
                    Weekends = new[] { "Friday", "Saturday" }
                },
                new {
                    Name = "Alexandria Tech Hub",
                    Slug = "alexandria-tech-hub",
                    VacationTypes = new[] { new { Name = "Annual", Allowance = 21 }, new { Name = "Sick", Allowance = 10 } },
                    Weekends = new[] { "Friday", "Saturday" }
                },
                new {
                    Name = "Delta Digital Systems",
                    Slug = "delta-digital-systems",
                    VacationTypes = new[] { new { Name = "Casual", Allowance = 10 }, new { Name = "Emergency", Allowance = 5 } },
                    Weekends = new[] { "Saturday", "Sunday" }
                },
                new {
                    Name = "Enozom Tech Solutions",
                    Slug = "enozom-tech",
                    VacationTypes = new[] { new { Name = "Annual", Allowance = 14 }, new { Name = "Sick", Allowance = 7 } },
                    Weekends = new[] { "Friday", "Saturday" }
                }
            };

            foreach (var compInfo in companiesData)
            {
                var company = new Company
                {
                    Name = compInfo.Name,
                    Slug = compInfo.Slug
                };
                context.Companies.Add(company);
                await context.SaveChangesAsync();

                var hqBranch = new Branch { CompanyId = company.Id, Name = $"{company.Name} - HQ", Location = "Downtown" };
                var regionalBranch = new Branch { CompanyId = company.Id, Name = $"{company.Name} - Regional", Location = "Suburbs" };
                context.Branches.AddRange(hqBranch, regionalBranch);
                await context.SaveChangesAsync();

                foreach (var day in compInfo.Weekends)
                {
                    context.WeekendDays.Add(new WeekendDay { BranchId = hqBranch.Id, DayName = day });
                    context.WeekendDays.Add(new WeekendDay { BranchId = regionalBranch.Id, DayName = day });
                }

                foreach (var vt in compInfo.VacationTypes)
                {
                    context.VacationTypes.Add(new VacationType
                    {
                        CompanyId = company.Id,
                        Name = vt.Name,
                        DefaultAllowance = vt.Allowance
                    });
                }
                await context.SaveChangesAsync();
            }
        }

        // 4. Seed Employees, ApplicationUsers, and Balances
        if (!await context.Employees.AnyAsync())
        {
            var path = Path.Combine(seedFolder, "employees.json");
            if (File.Exists(path))
            {
                var json = await File.ReadAllTextAsync(path);
                var rawEmployees = JsonSerializer.Deserialize<List<JsonEmployeeDto>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (rawEmployees != null && employeeRole != null)
                {
                    var companies = await context.Companies.ToListAsync();
                    var branches = await context.Branches.ToListAsync();
                    var vacationTypes = await context.VacationTypes.ToListAsync();

                    foreach (var (empData, index) in rawEmployees.Select((val, i) => (val, i)))
                    {
                        var assignedCompany = companies[index % companies.Count];
                        var companyBranches = branches.Where(b => b.CompanyId == assignedCompany.Id).ToList();
                        var assignedBranch = companyBranches[index % companyBranches.Count];

                        var employee = new Employee
                        {
                            FirstName = empData.FirstName,
                            MiddleName = empData.MiddleName,
                            LastName = empData.LastName,
                            Email = empData.Email,
                            GenderTypeId = empData.GenderTypeId,
                            Birthdate = DateTime.Parse(empData.Birthdate),
                            CompanyId = assignedCompany.Id,
                            BranchId = assignedBranch.Id
                        };

                        context.Employees.Add(employee);
                        await context.SaveChangesAsync();

                        var compVacTypes = vacationTypes.Where(vt => vt.CompanyId == assignedCompany.Id).ToList();
                        foreach (var vt in compVacTypes)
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

            // 5. Seed Admin Account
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
