using System.Security.Claims;

namespace app1.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetCompanyId(this ClaimsPrincipal user)
    {
        var claim = user.FindFirst("CompanyId")
            ?? throw new InvalidOperationException("CompanyId claim missing from token.");
        return int.Parse(claim.Value);
    }

    public static int? GetEmployeeId(this ClaimsPrincipal user)
    {
        var claim = user.FindFirst("EmployeeId");
        return claim == null ? null : int.Parse(claim.Value);
    }

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole("Admin");
}
