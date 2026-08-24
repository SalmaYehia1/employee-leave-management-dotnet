// src/EmployeeLeaveManagement.Domain/Branch.cs
namespace EmployeeLeaveManagement.Domain;

public class Branch
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public string? Location { get; set; }

public string TimeZoneId { get; set; } = "UTC";
    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
    public ICollection<WeekendDay> WeekendDays { get; set; } = new List<WeekendDay>();
}