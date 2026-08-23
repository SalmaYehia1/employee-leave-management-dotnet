using EmployeeLeaveManagement.Domain;

namespace EmployeeLeaveManagement.Services;

public interface IJwtTokenService
{
    string GenerateToken(ApplicationUser user, IList<string> roles);
}
