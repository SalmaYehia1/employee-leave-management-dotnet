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
}
