namespace EmployeeLeaveManagement.Domain;

public class Role
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty; // "Admin" or "Employee"

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
