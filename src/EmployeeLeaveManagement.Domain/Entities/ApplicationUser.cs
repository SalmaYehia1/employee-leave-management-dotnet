using Microsoft.AspNetCore.Identity;

namespace EmployeeLeaveManagement.Domain;

public class ApplicationUser : IdentityUser
{
    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;
}
