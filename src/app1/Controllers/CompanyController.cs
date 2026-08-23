using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using EmployeeLeaveManagement.Repository;
using app1.Extensions;

namespace app1.Controllers;

[ApiController]
[Route("api/companies")]
[Authorize]
public class CompanyController : ControllerBase
{
    private readonly AppDbContext _context;

    public CompanyController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMyCompany()
    {
        var companyId = User.GetCompanyId();
        var company = await _context.Companies.FindAsync(companyId);
        if (company == null) return NotFound();
        return Ok(company);
    }
}
