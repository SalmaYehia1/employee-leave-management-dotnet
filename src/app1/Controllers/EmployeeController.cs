using Microsoft.AspNetCore.Mvc;
using EmployeeLeaveManagement.Services;
using app1.Dtos;

namespace app1.Controllers;

public class EmployeeController : Controller
{
    private readonly IEmployeeService _employeeService;

    public EmployeeController(IEmployeeService employeeService)
    {
        _employeeService = employeeService;
    }

    public async Task<IActionResult> Index(string? searchTerm)
    {
        var employees = string.IsNullOrWhiteSpace(searchTerm)
            ? await _employeeService.GetAllAsync()
            : await _employeeService.SearchEmployeesAsync(searchTerm);

        ViewData["SearchTerm"] = searchTerm;
        return View(employees);
    }

    public async Task<IActionResult> Details(int id)
    {
        var employee = await _employeeService.GetByIdAsync(id);
        if (employee == null) return NotFound();
        return View(employee);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var employee = await _employeeService.GetByIdAsync(id);
        if (employee == null) return NotFound();

        ViewData["GenderTypes"] = await _employeeService.GetGenderTypesAsync();
        return View(employee);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(EditEmployeeDto dto)
    {
        if (!ModelState.IsValid)
        {
            var employee = await _employeeService.GetByIdAsync(dto.Id);
            ViewData["GenderTypes"] = await _employeeService.GetGenderTypesAsync();
            return View(employee);
        }

        var success = await _employeeService.UpdateEmployeeWithBalancesAsync(
            dto.Id, dto.FirstName, dto.MiddleName, dto.LastName, dto.Email,
            dto.GenderTypeId, dto.Birthdate, dto.BalanceIds, dto.Balances, dto.Useds);

        if (!success) return NotFound();

        return RedirectToAction("Details", new { id = dto.Id });
    }
}
