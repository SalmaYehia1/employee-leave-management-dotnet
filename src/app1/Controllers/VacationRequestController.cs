using Microsoft.AspNetCore.Mvc;
using EmployeeLeaveManagement.Services;
using EmployeeLeaveManagement.Repository;
using Microsoft.EntityFrameworkCore;
using app1.Dtos;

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
    public async Task<IActionResult> Create(CreateVacationRequestDto dto)
    {
        if (!ModelState.IsValid)
        {
            ViewData["EmployeeId"] = dto.EmployeeId;
            ViewData["VacationTypes"] = await _context.VacationTypes.ToListAsync();
            return View();
        }

        var (success, error) = await _vacationRequestService.AddVacationRequestAsync(
            dto.EmployeeId, dto.VacationTypeId, dto.StartDate, dto.EndDate);

        if (!success)
        {
            ModelState.AddModelError("", error ?? "Request failed.");
            ViewData["EmployeeId"] = dto.EmployeeId;
            ViewData["VacationTypes"] = await _context.VacationTypes.ToListAsync();
            return View();
        }
        return RedirectToAction("Details", "Employee", new { id = dto.EmployeeId });
    }

    public async Task<IActionResult> VacationTypes()
    {
        var types = await _vacationRequestService.GetAllVacationTypesAsync();
        return View(types);
    }

    public IActionResult CreateVacationType()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> CreateVacationType(CreateVacationTypeDto dto)
    {
        if (!ModelState.IsValid)
            return View(dto);

        await _vacationRequestService.AddVacationTypeAsync(dto.Name, dto.DefaultAllowance);
        return RedirectToAction("VacationTypes");
    }

    public async Task<IActionResult> EditVacationType(int id)
    {
        var type = await _vacationRequestService.GetVacationTypeByIdAsync(id);
        if (type == null) return NotFound();
        return View(type);
    }

    [HttpPost]
    public async Task<IActionResult> EditVacationType(EditVacationTypeDto dto)
    {
        if (!ModelState.IsValid)
            return View(dto);

        await _vacationRequestService.UpdateVacationTypeAsync(dto.Id, dto.Name, dto.DefaultAllowance);
        return RedirectToAction("VacationTypes");
    }
}
