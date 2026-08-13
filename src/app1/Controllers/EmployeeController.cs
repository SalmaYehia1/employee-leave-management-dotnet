using Microsoft.AspNetCore.Mvc;
using EmployeeLeaveManagement.Services;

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
    public async Task<IActionResult> Edit(
        int id, string firstName, string middleName, string lastName,
        string? email, int genderTypeId, DateTime birthdate,
        List<int> balanceIds, List<int> balances, List<int> useds)
    {
        var success = await _employeeService.UpdateEmployeeWithBalancesAsync(
            id, firstName, middleName, lastName, email, genderTypeId, birthdate,
            balanceIds, balances, useds);

        if (!success) return NotFound();

        return RedirectToAction("Details", new { id });
    }
}
