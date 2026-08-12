using Microsoft.EntityFrameworkCore;
using EmployeeLeaveManagement.Domain;

namespace EmployeeLeaveManagement.Repository;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Employee> Employees { get; set; } = null!;
    public DbSet<VacationType> VacationTypes { get; set; } = null!;
    public DbSet<EmployeeVacationBalance> EmployeeVacationBalances { get; set; } = null!;
    public DbSet<VacationRequest> VacationRequests { get; set; } = null!;
    public DbSet<Skill> Skills { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Requirement 2 & 3: Seed predefined Vacation Types with default balances
        modelBuilder.Entity<VacationType>().HasData(
            new VacationType { Id = 1, Name = "Casual", DefaultAllowance = 7 },
            new VacationType { Id = 2, Name = "Schedule", DefaultAllowance = 14 }
        );

        // Note 1: Seed mandatory initial skill "ASP.NET"
        modelBuilder.Entity<Skill>().HasData(
            new Skill { Id = 1, Name = "ASP.NET" }
        );

        // Ensure an employee has only one balance entry per vacation type
        modelBuilder.Entity<EmployeeVacationBalance>()
            .HasIndex(b => new { b.EmployeeId, b.VacationTypeId })
            .IsUnique();
    }
}
