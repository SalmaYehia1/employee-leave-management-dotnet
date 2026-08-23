using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using EmployeeLeaveManagement.Services;
using app1.Extensions;

namespace app1.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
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
        var companyId = User.GetCompanyId();
        var days = await _vacationRequestService.GetWeekendDaysAsync(companyId);
        return Ok(days);
    }

    [HttpPost("weekend-days")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateWeekendDays([FromBody] List<string> dayNames)
    {
        var companyId = User.GetCompanyId();
        await _vacationRequestService.UpdateWeekendDaysAsync(companyId, dayNames);
        return NoContent();
    }
}
