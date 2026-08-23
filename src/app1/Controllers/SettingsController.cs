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
public class SettingsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IHubContext<VacationHub> _hubContext;

    public SettingsController(AppDbContext context, IHubContext<VacationHub> hubContext)
    {
        _context = context;
        _hubContext = hubContext;
    }

    [HttpGet("weekend-days")]
    public async Task<IActionResult> GetWeekendDays([FromQuery] int branchId)
    {
        var companyIdClaim = User.FindFirst("companyId")?.Value;
        if (string.IsNullOrEmpty(companyIdClaim) || !int.TryParse(companyIdClaim, out int companyId))
            return Unauthorized();

        var branchExists = await _context.Branches.AnyAsync(b => b.Id == branchId && b.CompanyId == companyId);
        if (!branchExists)
            return BadRequest("Branch not found in your company.");

        var days = await _context.WeekendDays
            .Where(w => w.BranchId == branchId)
            .Select(w => w.DayName)
            .ToListAsync();

        return Ok(days);
    }

    [HttpPost("weekend-days")]
    public async Task<IActionResult> UpdateWeekendDays([FromQuery] int branchId, [FromBody] List<string> days)
    {
        var companyIdClaim = User.FindFirst("companyId")?.Value;
        if (string.IsNullOrEmpty(companyIdClaim) || !int.TryParse(companyIdClaim, out int companyId))
            return Unauthorized();

        var branch = await _context.Branches.FirstOrDefaultAsync(b => b.Id == branchId && b.CompanyId == companyId);
        if (branch == null)
            return BadRequest("Branch not found in your company.");

        var existingDays = await _context.WeekendDays
            .Where(w => w.BranchId == branchId)
            .ToListAsync();
        
        _context.WeekendDays.RemoveRange(existingDays);

        if (days != null && days.Count > 0)
        {
            var newDays = days.Distinct().Select(d => new WeekendDay
            {
                BranchId = branchId,
                DayName = d
            });
            await _context.WeekendDays.AddRangeAsync(newDays);
        }

        await _context.SaveChangesAsync();

        // Broadcast real-time update when branch weekend days change
        await _hubContext.Clients.All.SendAsync("WeekendDaysUpdated", new { branchId });

        return Ok(new { message = "Branch weekend days updated successfully." });
    }
}