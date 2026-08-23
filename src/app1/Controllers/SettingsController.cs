using Microsoft.AspNetCore.Mvc;
using EmployeeLeaveManagement.Services;

namespace app1.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SettingsController : ControllerBase
{
    private readonly IVacationRequestService _vacationRequestService;

    public SettingsController(IVacationRequestService vacationRequestService)
    {
        _vacationRequestService = vacationRequestService;
    }

    [HttpGet("weekend-days")]
    public async Task<IActionResult> GetWeekendDays([FromQuery] int companyId)
    {
        var days = await _vacationRequestService.GetWeekendDaysAsync(companyId);
        return Ok(days);
    }

    [HttpPost("weekend-days")]
    public async Task<IActionResult> UpdateWeekendDays([FromQuery] int companyId, [FromBody] List<string> dayNames)
    {
        await _vacationRequestService.UpdateWeekendDaysAsync(companyId, dayNames);
        return NoContent();
    }
}
