using Microsoft.AspNetCore.Mvc;
using EmployeeLeaveManagement.Services;
using EmployeeLeaveManagement.Repository;
using Microsoft.EntityFrameworkCore;

namespace app1.Controllers;

public class VacationRequestController : Controller
{
    private readonly IVacationRequestService _vacationRequestService;
    private readonly AppDbContext _context;

    public VacationRequestController(IVacationRequestService vacationRequestService, AppDbContext context)
    {
        _vacationRequestService = vacationRequestService;
        _context = context;
    }

    public async Task<IActionResult> Create(int employeeId)
    {
        ViewData["EmployeeId"] = employeeId;
        ViewData["VacationTypes"] = await _context.VacationTypes.ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(int employeeId, int vacationTypeId, DateTime startDate, DateTime endDate)
    {
        var (success, error) = await _vacationRequestService.AddVacationRequestAsync(employeeId, vacationTypeId, startDate, endDate);
        if (!success)
        {
            ModelState.AddModelError("", error ?? "Request failed.");
            ViewData["EmployeeId"] = employeeId;
            ViewData["VacationTypes"] = await _context.VacationTypes.ToListAsync();
            return View();
        }
        return RedirectToAction("Details", "Employee", new { id = employeeId });
    }

    public async Task<IActionResult> CreateForAll()
    {
        ViewData["VacationTypes"] = await _context.VacationTypes.ToListAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> CreateForAll(int vacationTypeId, DateTime startDate, DateTime endDate)
    {
        var employees = await _context.Employees.ToListAsync();
        var errors = new List<string>();

        foreach (var emp in employees)
        {
            var (success, error) = await _vacationRequestService.AddVacationRequestAsync(emp.Id, vacationTypeId, startDate, endDate);
            if (!success)
                errors.Add($"{emp.FirstName} {emp.LastName}: {error}");
        }

        ViewData["Errors"] = errors;
        ViewData["SuccessCount"] = employees.Count - errors.Count;
        ViewData["VacationTypes"] = await _context.VacationTypes.ToListAsync();
        return View();
    }

    public IActionResult CreateVacationType()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> CreateVacationType(string name, int defaultAllowance, string? returnTo, int? employeeId)
    {
        await _vacationRequestService.AddVacationTypeAsync(name, defaultAllowance);

        if (returnTo == "single" && employeeId.HasValue)
            return RedirectToAction("Create", new { employeeId = employeeId.Value });

        return RedirectToAction("CreateForAll");
    }

    public async Task<IActionResult> VacationTypes()
    {
        var types = await _vacationRequestService.GetAllVacationTypesAsync();
        return View(types);
    }

    public async Task<IActionResult> EditVacationType(int id)
    {
        var type = await _vacationRequestService.GetVacationTypeByIdAsync(id);
        if (type == null) return NotFound();
        return View(type);
    }

    [HttpPost]
    public async Task<IActionResult> EditVacationType(int id, string name, int defaultAllowance)
    {
        await _vacationRequestService.UpdateVacationTypeAsync(id, name, defaultAllowance);
        return RedirectToAction("VacationTypes");
    }
}
