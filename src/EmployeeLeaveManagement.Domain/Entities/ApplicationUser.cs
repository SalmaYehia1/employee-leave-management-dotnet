using Microsoft.AspNetCore.Identity;

namespace EmployeeLeaveManagement.Domain;

public class ApplicationUser : IdentityUser
{
    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    public int? EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
