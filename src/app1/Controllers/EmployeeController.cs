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

    // Called live, as-you-type, via fetch() - returns just the list HTML fragment
    public async Task<IActionResult> Search(string? searchTerm)
    {
        var employees = string.IsNullOrWhiteSpace(searchTerm)
            ? await _employeeService.GetAllAsync()
            : await _employeeService.SearchEmployeesAsync(searchTerm);

        return PartialView("_EmployeeListPartial", employees);
    }

    public async Task<IActionResult> Details(int id)
    {
        var employee = await _employeeService.GetByIdAsync(id);
        if (employee == null) return NotFound();
        return View(employee);
    }

    public async Task<IActionResult> Create()
    {
        ViewData["GenderTypes"] = await _employeeService.GetGenderTypesAsync();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateEmployeeDto dto)
    {
        if (!ModelState.IsValid)
        {
            ViewData["GenderTypes"] = await _employeeService.GetGenderTypesAsync();
            return View(dto);
        }

        var employee = await _employeeService.CreateEmployeeAsync(
            dto.FirstName, dto.MiddleName, dto.LastName, dto.Email, dto.GenderTypeId, dto.Birthdate);

        return RedirectToAction("Details", new { id = employee.Id });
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
            var invalidEmployee = await _employeeService.GetByIdAsync(dto.Id);
            ViewData["GenderTypes"] = await _employeeService.GetGenderTypesAsync();
            return View(invalidEmployee);
        }

        var (success, conflict) = await _employeeService.UpdateEmployeeWithBalancesAsync(
            dto.Id, dto.FirstName, dto.MiddleName, dto.LastName, dto.Email,
            dto.GenderTypeId, dto.Birthdate, dto.BalanceIds, dto.Balances, dto.Useds, dto.RowVersions);

        if (!success)
        {
            if (conflict)
            {
                var freshEmployee = await _employeeService.GetByIdAsync(dto.Id);
                ViewData["GenderTypes"] = await _employeeService.GetGenderTypesAsync();
                ViewData["ConcurrencyError"] = "Someone else updated this employee while you were editing. Please review the current data below and try again.";
                return View(freshEmployee);
            }
            return NotFound();
        }

        return RedirectToAction("Details", new { id = dto.Id });
    }
}
