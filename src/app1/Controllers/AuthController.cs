using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using EmployeeLeaveManagement.Domain;
using EmployeeLeaveManagement.Repository;
using EmployeeLeaveManagement.Services;
using app1.Dtos;

namespace app1.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly AppDbContext _context;

    public AuthController(UserManager<ApplicationUser> userManager, IJwtTokenService jwtTokenService, AppDbContext context)
    {
        _userManager = userManager;
        _jwtTokenService = jwtTokenService;
        _context = context;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var user = await _userManager.FindByEmailAsync(dto.Email);
        if (user == null) return Unauthorized("Invalid email or password.");

        var passwordValid = await _userManager.CheckPasswordAsync(user, dto.Password);
        if (!passwordValid) return Unauthorized("Invalid email or password.");

        var roles = await _context.UserRoles
            .Where(ur => ur.UserId == user.Id)
            .Include(ur => ur.Role)
            .Select(ur => ur.Role.Name)
            .ToListAsync();

        var token = _jwtTokenService.GenerateToken(user, roles);

        return Ok(new
        {
            token,
            role = roles.FirstOrDefault(),
            companyId = user.CompanyId,
            employeeId = user.EmployeeId
        });
    }
}
