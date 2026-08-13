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
    public async Task<IActionResult> GetWeekendDays()
    {
        var days = await _vacationRequestService.GetWeekendDaysAsync();
        return Ok(days);
    }

    [HttpPost("weekend-days")]
    public async Task<IActionResult> UpdateWeekendDays([FromBody] List<string> dayNames)
    {
        await _vacationRequestService.UpdateWeekendDaysAsync(dayNames);
        return NoContent();
    }
}
