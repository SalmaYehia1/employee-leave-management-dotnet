using Microsoft.EntityFrameworkCore;
using EmployeeLeaveManagement.Domain;

namespace EmployeeLeaveManagement.Repository;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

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

        modelBuilder.Entity<EmployeeVacationBalance>()
            .HasIndex(b => new { b.EmployeeId, b.VacationTypeId })
            .IsUnique();

     modelBuilder.Entity<EmployeeVacationBalance>()
    .Property(b => b.RowVersion)
    .IsRowVersion();
}}
