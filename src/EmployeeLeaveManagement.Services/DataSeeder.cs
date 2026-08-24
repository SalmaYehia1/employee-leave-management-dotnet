using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using EmployeeLeaveManagement.Domain;
using EmployeeLeaveManagement.Repository;
using EmployeeLeaveManagement.Services;
using Qdrant.Client;
using Qdrant.Client.Grpc;

namespace EmployeeLeaveManagement.Services;

public static class DataSeeder
{
    public static async Task SeedAsync(
        AppDbContext context, 
        UserManager<ApplicationUser> userManager,
        QdrantClient qdrantClient,
        IOllamaAiService ollamaService)
    {
        await context.Database.EnsureCreatedAsync();

        // 1. Seed Roles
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

        // 3. Seed Companies, Branches, Vacation Types, and Weekend Days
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
                    VacationTypes = new[] { new { Name = "Casual", Allowance = 7 }, new { Name = "Sick", Allowance = 14 } },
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

                var hqBranch = new Branch { CompanyId = company.Id, Name = $"{company.Name} - HQ", Location = "Egypt", TimeZoneId = "Egypt Standard Time" };
                var regionalBranch = new Branch { CompanyId = company.Id, Name = $"{company.Name} - Regional", Location = "Suburbs", TimeZoneId = "Egypt Standard Time" };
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

        // 4. Seed Employees, ApplicationUsers, Balances, and Qdrant Vectors
        if (!await context.Employees.AnyAsync() && employeeRole != null)
        {
            var companies = await context.Companies.ToListAsync();
            var branches = await context.Branches.ToListAsync();
            var vacationTypes = await context.VacationTypes.ToListAsync();
            var maleGenderId = await context.GenderTypes.Where(g => g.Name == "Male").Select(g => g.Id).FirstAsync();
            var femaleGenderId = await context.GenderTypes.Where(g => g.Name == "Female").Select(g => g.Id).FirstAsync();

            var inlineEmployees = new[]
            {
                new { FirstName = "Ahmed", MiddleName = "Ali", LastName = "Hassan", Email = "ahmed.employee1@nilesoftware.com", Gender = maleGenderId, Birth = "1992-05-14", Summary = "Senior Software Engineer - React and Node.js fullstack specialist" },
                new { FirstName = "Mona", MiddleName = "Youssef", LastName = "Ibrahim", Email = "mona.employee1@alextech.com", Gender = femaleGenderId, Birth = "1995-08-22", Summary = "Frontend UI Developer - Expert in TailwindCSS, Vue, and React UI components" },
                new { FirstName = "Khaled", MiddleName = "Mahmoud", LastName = "Samir", Email = "khaled.employee1@deltadigital.com", Gender = maleGenderId, Birth = "1990-12-01", Summary = "Backend Engineer - C# .NET Core, Microservices, and SQL Server databases" },
                new { FirstName = "Salma", MiddleName = "Nabil", LastName = "Fouad", Email = "salma.employee1@enozomtech.com", Gender = femaleGenderId, Birth = "1996-03-30", Summary = "Full Stack Developer - Angular, ASP.NET Core, and cloud infrastructure" },
                new { FirstName = "Youssef", MiddleName = "Tarek", LastName = "Mostafa", Email = "youssef.employee1@nilesoftware.com", Gender = maleGenderId, Birth = "1993-02-18", Summary = "DevOps Engineer - Docker, Kubernetes, CI/CD pipelines, and AWS infrastructure" },
                new { FirstName = "Nour", MiddleName = "Adel", LastName = "Shawky", Email = "nour.employee1@alextech.com", Gender = femaleGenderId, Birth = "1994-07-09", Summary = "Data Scientist - Python, machine learning, and predictive analytics" },
                new { FirstName = "Omar", MiddleName = "Fathy", LastName = "Rashad", Email = "omar.employee1@deltadigital.com", Gender = maleGenderId, Birth = "1991-11-27", Summary = "Mobile Developer - Native iOS Swift and cross-platform Flutter applications" },
                new { FirstName = "Yara", MiddleName = "Sameh", LastName = "Ezzat", Email = "yara.employee1@enozomtech.com", Gender = femaleGenderId, Birth = "1997-01-15", Summary = "QA Automation Engineer - Selenium, Cypress, and end-to-end test frameworks" },
                new { FirstName = "Karim", MiddleName = "Hany", LastName = "Nassar", Email = "karim.employee1@nilesoftware.com", Gender = maleGenderId, Birth = "1989-09-03", Summary = "Engineering Manager - Leads agile teams and oversees product delivery roadmaps" },
                new { FirstName = "Dina", MiddleName = "Wael", LastName = "Kamal", Email = "dina.employee1@alextech.com", Gender = femaleGenderId, Birth = "1996-04-21", Summary = "UX/UI Designer - Figma prototyping, user research, and design systems" },
                new { FirstName = "Sherif", MiddleName = "Amr", LastName = "Gaber", Email = "sherif.employee1@deltadigital.com", Gender = maleGenderId, Birth = "1990-06-11", Summary = "Cybersecurity Analyst - Penetration testing, threat detection, and network security" },
                new { FirstName = "Rana", MiddleName = "Emad", LastName = "Sobhy", Email = "rana.employee1@enozomtech.com", Gender = femaleGenderId, Birth = "1998-03-05", Summary = "Junior Software Developer - Learning C#, ASP.NET Core, and REST API design" },
                new { FirstName = "Tamer", MiddleName = "Ashraf", LastName = "Zaki", Email = "tamer.employee1@nilesoftware.com", Gender = maleGenderId, Birth = "1988-12-19", Summary = "Database Administrator - SQL Server performance tuning and backup strategy" },
                new { FirstName = "Heba", MiddleName = "Magdy", LastName = "Roushdy", Email = "heba.employee1@alextech.com", Gender = femaleGenderId, Birth = "1995-10-08", Summary = "Product Manager - Roadmap planning, stakeholder communication, and market research" },
                new { FirstName = "Mahmoud", MiddleName = "Reda", LastName = "Aboul-Fotouh", Email = "mahmoud.employee1@deltadigital.com", Gender = maleGenderId, Birth = "1992-08-30", Summary = "Cloud Solutions Architect - Azure infrastructure design and serverless computing" },
                new { FirstName = "Aya", MiddleName = "Sameer", LastName = "Farouk", Email = "aya.employee1@enozomtech.com", Gender = femaleGenderId, Birth = "1997-05-25", Summary = "Technical Writer - API documentation, developer guides, and knowledge base content" },
                
                // Additional bulk seeded employees
                new { FirstName = "Hassan", MiddleName = "Ibrahim", LastName = "Salama", Email = "hassan.ibrahim@nilesoftware.com", Gender = maleGenderId, Birth = "1991-03-12", Summary = "Senior DevOps - Terraform, AWS ECS, and Docker containerization expert" },
                new { FirstName = "Nermine", MiddleName = "Kamal", LastName = "Said", Email = "nermine.said@alextech.com", Gender = femaleGenderId, Birth = "1994-11-04", Summary = "Scrum Master - Agile coaching, sprint planning, and team velocity optimization" },
                new { FirstName = "Ziad", MiddleName = "Walid", LastName = "El-Sayed", Email = "ziad.elsayed@deltadigital.com", Gender = maleGenderId, Birth = "1993-07-19", Summary = "Blockchain Developer - Smart contracts, Solidity, and Web3 integration" },
                new { FirstName = "Farida", MiddleName = "Hossam", LastName = "Mounir", Email = "farida.mounir@enozomtech.com", Gender = femaleGenderId, Birth = "1996-09-14", Summary = "Frontend Engineer - React Native mobile applications and state management" },
                new { FirstName = "Mostafa", MiddleName = "Adham", LastName = "Bakry", Email = "mostafa.bakry@nilesoftware.com", Gender = maleGenderId, Birth = "1987-04-29", Summary = "Principal Architect - System design, micro-frontends, and enterprise security" },
                new { FirstName = "Radwa", MiddleName = "Tamer", LastName = "Gamil", Email = "radwa.gamil@alextech.com", Gender = femaleGenderId, Birth = "1995-12-03", Summary = "Data Analyst - PowerBI reporting, SQL queries, and business intelligence" },
                new { FirstName = "Ehab", MiddleName = "Mamdouh", LastName = "Naguib", Email = "ehab.naguib@deltadigital.com", Gender = maleGenderId, Birth = "1990-01-25", Summary = "Embedded Systems Engineer - IoT devices, C++, and hardware communication protocols" },
                new { FirstName = "Mariam", MiddleName = "Saeed", LastName = "Lotfy", Email = "mariam.lotfy@enozomtech.com", Gender = femaleGenderId, Birth = "1998-06-17", Summary = "UI Designer - Design thinking, wireframing, and user testing workshops" },
                new { FirstName = "Amr", MiddleName = "Khairy", LastName = "Diab", Email = "amr.diab@nilesoftware.com", Gender = maleGenderId, Birth = "1992-10-10", Summary = "Backend Developer - Node.js, Express, PostgreSQL, and Redis caching layers" },
                new { FirstName = "Passant", MiddleName = "Nabil", LastName = "Helmy", Email = "passant.helmy@alextech.com", Gender = femaleGenderId, Birth = "1993-05-18", Summary = "HR Technical Recruiter - Tech talent acquisition, sourcing, and interviewing" },
                new { FirstName = "Tarek", MiddleName = "Fouad", LastName = "El-Sherif", Email = "tarek.elsherif@deltadigital.com", Gender = maleGenderId, Birth = "1989-08-14", Summary = "IT Support Specialist - Network troubleshooting, hardware maintenance, and Active Directory" },
                new { FirstName = "Dania", MiddleName = "Ramy", LastName = "Kamel", Email = "dania.kamel@enozomtech.com", Gender = femaleGenderId, Birth = "1997-11-29", Summary = "Marketing Specialist - Digital campaigns, SEO optimization, and social media analytics" },
                new { FirstName = "Bassem", MiddleName = "Yasser", LastName = "Othman", Email = "bassem.othman@nilesoftware.com", Gender = maleGenderId, Birth = "1991-02-07", Summary = "Software Engineer - Golang microservices and high-throughput API design" },
                new { FirstName = "Lamia", MiddleName = "Ashraf", LastName = "Badr", Email = "lamia.badr@alextech.com", Gender = femaleGenderId, Birth = "1994-03-22", Summary = "AI/ML Engineer - Large language models, RAG pipelines, and vector databases like Qdrant" }
            };

            int currentYear = 2026;
            var qdrantPoints = new List<PointStruct>();

            foreach (var (empData, index) in inlineEmployees.Select((val, i) => (val, i)))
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
                    GenderTypeId = empData.Gender,
                    Birthdate = DateTime.Parse(empData.Birth),
                    CompanyId = assignedCompany.Id,
                    BranchId = assignedBranch.Id,
                    ProfileSummary = empData.Summary
                };

                context.Employees.Add(employee);
                await context.SaveChangesAsync();

                // Vacation Balances
                var compVacTypes = vacationTypes.Where(vt => vt.CompanyId == assignedCompany.Id).ToList();
                foreach (var vt in compVacTypes)
                {
                    context.EmployeeVacationBalances.Add(new EmployeeVacationBalance
                    {
                        EmployeeId = employee.Id,
                        VacationTypeId = vt.Id,
                        Year = currentYear,
                        Balance = vt.DefaultAllowance,
                        Used = 0
                    });
                }
                await context.SaveChangesAsync();

                // Identity User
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

                // Generate vector embedding for Qdrant
                try
                {
                    var vector = await ollamaService.GenerateEmbeddingAsync(empData.Summary);
                    if (vector.Length > 0)
                    {
                        qdrantPoints.Add(new PointStruct
                        {
                            Id = (ulong)employee.Id,
                            Vectors = vector,
                            Payload =
                            {
                                ["employee_id"] = employee.Id,
                                ["company_id"] = employee.CompanyId,
                                ["full_name"] = employee.FullName
                            }
                        });
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Embedding generation skipped for employee {employee.Id}: {ex.Message}");
                }
            }

            // Ensure Qdrant collection exists and upsert initial points
            try
            {
                var collections = await qdrantClient.ListCollectionsAsync();
                if (!collections.Contains("employee_profiles"))
                {
                    await qdrantClient.CreateCollectionAsync("employee_profiles", new VectorParams { Size = 768, Distance = Distance.Cosine });
                }

                if (qdrantPoints.Any())
                {
                    await qdrantClient.UpsertAsync("employee_profiles", qdrantPoints);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Qdrant initialization error: {ex.Message}");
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