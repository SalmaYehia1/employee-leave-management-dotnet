using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using EmployeeLeaveManagement.Domain;

namespace EmployeeLeaveManagement.Repository;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Company> Companies { get; set; } = null!;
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

        modelBuilder.Entity<ApplicationUser>()
            .HasOne(u => u.Company)
            .WithMany()
            .HasForeignKey(u => u.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<EmployeeVacationBalance>()
            .HasIndex(b => new { b.EmployeeId, b.VacationTypeId })
            .IsUnique();

        modelBuilder.Entity<EmployeeVacationBalance>()
            .Property(b => b.RowVersion)
            .IsRowVersion();

        modelBuilder.Entity<Employee>()
            .Property(e => e.RowVersion)
            .IsRowVersion();

        // A company's Employees, VacationTypes, and WeekendDays are deleted
        // if the company itself is deleted (cascade)
        modelBuilder.Entity<Employee>()
            .HasOne(e => e.Company)
            .WithMany(c => c.Employees)
            .HasForeignKey(e => e.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<VacationType>()
            .HasOne(v => v.Company)
            .WithMany(c => c.VacationTypes)
            .HasForeignKey(v => v.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<WeekendDay>()
            .HasOne(w => w.Company)
            .WithMany(c => c.WeekendDays)
            .HasForeignKey(w => w.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
