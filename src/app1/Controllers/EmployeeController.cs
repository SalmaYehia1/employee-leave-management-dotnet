using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using EmployeeLeaveManagement.Repository;
using System.Security.Claims;
using EmployeeLeaveManagement.Services.Hubs;
using EmployeeLeaveManagement.Services;

namespace EmployeeLeaveManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class EmployeeController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IHubContext<VacationHub> _hubContext;

    public EmployeeController(AppDbContext context, IHubContext<VacationHub> hubContext)
    {
        _context = context;
        _hubContext = hubContext;
    }

    [HttpGet("semantic-search")]
    public async Task<IActionResult> SemanticSearch([FromQuery] string query, [FromServices] ISemanticSearchService searchService)
    {
        var companyIdClaim = User.FindFirst("CompanyId")?.Value;
        if (string.IsNullOrEmpty(companyIdClaim) || !int.TryParse(companyIdClaim, out int companyId))
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(query))
            return BadRequest("Search query is required.");

        // 1. Get ordered matching IDs from your AI Semantic Search service
        var matchingIds = await searchService.SearchEmployeesAsync(query, companyId);

        if (matchingIds == null || !matchingIds.Any())
            return Ok(new List<object>());

        // 2. Fetch employees from the DB, including Branch data for better context
        var employees = await _context.Employees
            .Include(e => e.Branch)
            .Where(e => matchingIds.Contains(e.Id) && e.CompanyId == companyId)
            .ToListAsync();

        // 3. Preserve AI relevance ordering and shape the data dynamically
        var orderedEmployees = matchingIds
            .Select(id => employees.FirstOrDefault(e => e.Id == id))
            .Where(e => e != null)
            .Select(e => new 
            {
                e.Id,
                FullName = e.FullName, 
                e.Email,
                BranchName = e.Branch?.Name ?? "No Branch Assigned",
                e.ProfileSummary,
                SearchContext = $"Matches query '{query}' in profile summary." 
            })
            .ToList();

        return Ok(orderedEmployees);
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMyProfile()
    {
        var employeeIdClaim = User.FindFirst("EmployeeId")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(employeeIdClaim) || !int.TryParse(employeeIdClaim, out int employeeId))
            return Unauthorized();

        var employee = await _context.Employees
            .Include(e => e.Branch)
            .Include(e => e.Company)
            .Include(e => e.VacationBalances) 
                .ThenInclude(vb => vb.VacationType)
            .Include(e => e.VacationRequests)
                .ThenInclude(vr => vr.VacationType)
            .FirstOrDefaultAsync(e => e.Id == employeeId);

        if (employee == null)
            return NotFound("Employee profile not found.");

        return Ok(employee);
    }

    [HttpGet]
    public async Task<IActionResult> GetEmployees([FromQuery] string? searchTerm, [FromQuery] int? branchId)
    {
        var companyIdClaim = User.FindFirst("CompanyId")?.Value;
        if (string.IsNullOrEmpty(companyIdClaim) || !int.TryParse(companyIdClaim, out int companyId))
            return Unauthorized();

        var query = _context.Employees
            .Where(e => e.CompanyId == companyId)
            .AsQueryable();

        if (branchId.HasValue && branchId.Value > 0)
        {
            query = query.Where(e => e.BranchId == branchId.Value);
        }

        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(e => 
                e.FirstName.Contains(searchTerm) || 
                e.LastName.Contains(searchTerm) || 
                (e.Email != null && e.Email.Contains(searchTerm)));
        }

        var employees = await query.ToListAsync();
        return Ok(employees);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetEmployeeById(int id)
    {
        var companyIdClaim = User.FindFirst("CompanyId")?.Value;
        if (string.IsNullOrEmpty(companyIdClaim) || !int.TryParse(companyIdClaim, out int companyId))
            return Unauthorized();

        var employee = await _context.Employees
            .Include(e => e.VacationBalances)
                .ThenInclude(vb => vb.VacationType)
            .Include(e => e.VacationRequests)
                .ThenInclude(vr => vr.VacationType)
            .FirstOrDefaultAsync(e => e.Id == id && e.CompanyId == companyId);

        if (employee == null)
            return NotFound("Employee not found.");

        return Ok(employee);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateEmployee(int id, [FromBody] UpdateEmployeeDto dto)
    {
        var companyIdClaim = User.FindFirst("CompanyId")?.Value;
        if (string.IsNullOrEmpty(companyIdClaim) || !int.TryParse(companyIdClaim, out int companyId))
            return Unauthorized();

        var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Id == id && e.CompanyId == companyId);
        if (employee == null)
            return NotFound("Employee not found.");

        // Only updating basic fields, ignoring Qdrant/Embeddings entirely here
        employee.FirstName = dto.FirstName;
        employee.MiddleName = dto.MiddleName ?? string.Empty;
        employee.LastName = dto.LastName;
        employee.Email = dto.Email;
        employee.ProfileSummary = dto.ProfileSummary ?? employee.ProfileSummary;
        employee.Birthdate = DateTime.Parse(dto.Birthdate);
        
        if (dto.BranchId > 0)
        {
            var branchExists = await _context.Branches.AnyAsync(b => b.Id == dto.BranchId && b.CompanyId == companyId);
            if (branchExists)
            {
                employee.BranchId = dto.BranchId;
            }
        }

        await _context.SaveChangesAsync();

        // Broadcast the update via SignalR hub so any connected employee/admin screen updates instantly
        await _hubContext.Clients.All.SendAsync("EmployeeUpdated", new { employeeId = employee.Id });

        return Ok(new { message = "Employee updated successfully", employeeId = employee.Id, branchId = employee.BranchId });
    }
}

public class UpdateEmployeeDto
{
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Birthdate { get; set; } = string.Empty;
    public int BranchId { get; set; }
    public string? ProfileSummary { get; set; }
}