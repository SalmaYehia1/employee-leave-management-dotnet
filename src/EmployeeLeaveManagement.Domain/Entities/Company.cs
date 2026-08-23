namespace EmployeeLeaveManagement.Domain;

public class Company
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
    public ICollection<Branch> Branches { get; set; } = new List<Branch>();
    public ICollection<VacationType> VacationTypes { get; set; } = new List<VacationType>();
}
