using Microsoft.AspNetCore.Mvc;
using EmployeeLeaveManagement.Services;

namespace app1.Controllers;

public class SettingsController : Controller
{
    private readonly IVacationRequestService _vacationRequestService;

    public SettingsController(IVacationRequestService vacationRequestService)
    {
        _vacationRequestService = vacationRequestService;
    }

    public async Task<IActionResult> WeekendDays()
    {
        var currentWeekendDays = await _vacationRequestService.GetWeekendDaysAsync();
        ViewData["CurrentWeekendDays"] = currentWeekendDays;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> WeekendDays(List<string> selectedDays)
    {
        await _vacationRequestService.UpdateWeekendDaysAsync(selectedDays ?? new List<string>());
        return RedirectToAction("WeekendDays");
    }
}
