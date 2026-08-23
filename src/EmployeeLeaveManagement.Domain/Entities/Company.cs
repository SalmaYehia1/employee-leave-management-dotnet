namespace EmployeeLeaveManagement.Domain;

public class Company
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
    public ICollection<VacationType> VacationTypes { get; set; } = new List<VacationType>();
    public ICollection<WeekendDay> WeekendDays { get; set; } = new List<WeekendDay>();
}
