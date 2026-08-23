using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using EmployeeLeaveManagement.Domain;
using EmployeeLeaveManagement.Repository;
using EmployeeLeaveManagement.Services.Hubs;

namespace EmployeeLeaveManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class BranchesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IHubContext<VacationHub> _hubContext;

    public BranchesController(AppDbContext context, IHubContext<VacationHub> hubContext)
    {
        _context = context;
        _hubContext = hubContext;
    }

    [HttpGet]
    public async Task<IActionResult> GetBranches()
    {
        var companyIdClaim = User.FindFirst("companyId")?.Value;
        if (string.IsNullOrEmpty(companyIdClaim) || !int.TryParse(companyIdClaim, out int companyId))
            return Unauthorized();

        var branches = await _context.Branches
            .Where(b => b.CompanyId == companyId)
            .Select(b => new {
                b.Id,
                b.Name,
                b.Location,
                b.CompanyId
            })
            .ToListAsync();

        return Ok(branches);
    }

    [HttpPost]
    public async Task<IActionResult> CreateBranch([FromBody] CreateBranchDto dto)
    {
        var companyIdClaim = User.FindFirst("companyId")?.Value;
        if (string.IsNullOrEmpty(companyIdClaim) || !int.TryParse(companyIdClaim, out int companyId))
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest("Branch name is required.");

        var branch = new Branch
        {
            Name = dto.Name.Trim(),
            Location = dto.Location?.Trim() ?? "Main",
            CompanyId = companyId
        };

        _context.Branches.Add(branch);
        await _context.SaveChangesAsync();

        _context.WeekendDays.AddRange(
            new WeekendDay { BranchId = branch.Id, DayName = "Friday" },
            new WeekendDay { BranchId = branch.Id, DayName = "Saturday" }
        );
        await _context.SaveChangesAsync();

        // Broadcast real-time update when a branch is created
        await _hubContext.Clients.All.SendAsync("BranchCreated", new { branchId = branch.Id });

        return Ok(branch);
    }
}

public class CreateBranchDto
{
    public string Name { get; set; } = string.Empty;
    public string? Location { get; set; }
}