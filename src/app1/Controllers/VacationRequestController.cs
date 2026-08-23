using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using EmployeeLeaveManagement.Services;
using EmployeeLeaveManagement.Repository;
using EmployeeLeaveManagement.Services.Hubs;

namespace EmployeeLeaveManagement.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class VacationRequestController : ControllerBase
{
    private readonly IVacationRequestService _vacationRequestService;
    private readonly AppDbContext _context;
    private readonly IHubContext<VacationHub> _hubContext;

    public VacationRequestController(
        IVacationRequestService vacationRequestService, 
        AppDbContext context,
        IHubContext<VacationHub> hubContext)
    {
        _vacationRequestService = vacationRequestService;
        _context = context;
        _hubContext = hubContext;
    }

    [HttpPost]
    public async Task<IActionResult> AddVacationRequest([FromBody] VacationRequestDto dto)
    {
        var companyIdClaim = User.FindFirst("companyId")?.Value;
        if (string.IsNullOrEmpty(companyIdClaim) || !int.TryParse(companyIdClaim, out int companyId))
            return Unauthorized();

        var employee = await _context.Employees.FindAsync(dto.EmployeeId);
        if (employee == null || employee.CompanyId != companyId)
            return BadRequest("Employee does not belong to your company.");

        var (success, error) = await _vacationRequestService.AddVacationRequestAsync(
            dto.EmployeeId, 
            dto.VacationTypeId, 
            dto.StartDate, 
            dto.EndDate, 
            companyId
        );

        if (!success)
            return BadRequest(error);

        // Broadcast real-time update when a vacation request is submitted
        await _hubContext.Clients.All.SendAsync("EmployeeUpdated", new { employeeId = dto.EmployeeId });

        return Ok(new { message = "Vacation request submitted successfully." });
    }

    [HttpGet("types")]
    public async Task<IActionResult> GetVacationTypes()
    {
        var companyIdClaim = User.FindFirst("companyId")?.Value;
        if (string.IsNullOrEmpty(companyIdClaim) || !int.TryParse(companyIdClaim, out int companyId))
            return Unauthorized();

        var types = await _vacationRequestService.GetAllVacationTypesAsync(companyId);
        return Ok(types);
    }
}

public class VacationRequestDto
{
    public int EmployeeId { get; set; }
    public int VacationTypeId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}