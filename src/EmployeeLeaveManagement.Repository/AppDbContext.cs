using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using EmployeeLeaveManagement.Domain;

namespace EmployeeLeaveManagement.Repository;

public class AppDbContext : IdentityUserContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Company> Companies { get; set; } = null!;
    public DbSet<Branch> Branches { get; set; } = null!;
    public DbSet<Employee> Employees { get; set; } = null!;
    public DbSet<GenderType> GenderTypes { get; set; } = null!;
    public DbSet<VacationType> VacationTypes { get; set; } = null!;
    public DbSet<EmployeeVacationBalance> EmployeeVacationBalances { get; set; } = null!;
    public DbSet<VacationRequest> VacationRequests { get; set; } = null!;
    public DbSet<Skill> Skills { get; set; } = null!;
    public DbSet<WeekendDay> WeekendDays { get; set; } = null!;
    public DbSet<Role> Roles { get; set; } = null!;
    public DbSet<UserRole> UserRoles { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationUser>()
            .HasOne(u => u.Company)
            .WithMany()
            .HasForeignKey(u => u.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ApplicationUser>()
            .HasOne(u => u.Employee)
            .WithMany()
            .HasForeignKey(u => u.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<UserRole>()
            .HasKey(ur => new { ur.UserId, ur.RoleId });

        modelBuilder.Entity<UserRole>()
            .HasOne(ur => ur.User)
            .WithMany(u => u.UserRoles)
            .HasForeignKey(ur => ur.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserRole>()
            .HasOne(ur => ur.Role)
            .WithMany(r => r.UserRoles)
            .HasForeignKey(ur => ur.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Role>()
            .HasIndex(r => r.Name)
            .IsUnique();

        // One balance row per employee, per vacation type, per year —
        // this is what allows old years to stay as history instead of
        // being overwritten when a new year's balance is created.
        modelBuilder.Entity<EmployeeVacationBalance>()
            .HasIndex(b => new { b.EmployeeId, b.VacationTypeId, b.Year })
            .IsUnique();

        modelBuilder.Entity<EmployeeVacationBalance>()
            .Property(b => b.RowVersion)
            .IsRowVersion();

        modelBuilder.Entity<Employee>()
            .Property(e => e.RowVersion)
            .IsRowVersion();

        modelBuilder.Entity<Company>()
            .HasMany(c => c.Branches)
            .WithOne(b => b.Company)
            .HasForeignKey(b => b.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Employee>()
            .HasOne(e => e.Company)
            .WithMany(c => c.Employees)
            .HasForeignKey(e => e.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Employee>()
            .HasOne(e => e.Branch)
            .WithMany(b => b.Employees)
            .HasForeignKey(e => e.BranchId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<VacationType>()
            .HasOne(v => v.Company)
            .WithMany(c => c.VacationTypes)
            .HasForeignKey(v => v.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<WeekendDay>()
            .HasOne(w => w.Branch)
            .WithMany(b => b.WeekendDays)
            .HasForeignKey(w => w.BranchId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
