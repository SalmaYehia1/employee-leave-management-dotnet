using Microsoft.AspNetCore.Mvc;
using EmployeeLeaveManagement.Services;
using app1.Dtos;

namespace app1.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EmployeeController : ControllerBase
{
    private readonly IEmployeeService _employeeService;

    public EmployeeController(IEmployeeService employeeService)
    {
        _employeeService = employeeService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? searchTerm)
    {
        var employees = string.IsNullOrWhiteSpace(searchTerm)
            ? await _employeeService.GetAllAsync()
            : await _employeeService.SearchEmployeesAsync(searchTerm);

        return Ok(employees);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var employee = await _employeeService.GetByIdAsync(id);
        if (employee == null) return NotFound();
        return Ok(employee);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateEmployeeDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var employee = await _employeeService.CreateEmployeeAsync(
            dto.FirstName, dto.MiddleName, dto.LastName, dto.Email, dto.GenderTypeId, dto.Birthdate);

        return CreatedAtAction(nameof(GetById), new { id = employee.Id }, employee);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Edit(int id, [FromBody] EditEmployeeDto dto)
    {
        if (id != dto.Id) return BadRequest("ID mismatch in request.");
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var (success, conflict) = await _employeeService.UpdateEmployeeWithBalancesAsync(
            dto.Id, dto.FirstName, dto.MiddleName, dto.LastName, dto.Email,
            dto.GenderTypeId, dto.Birthdate, dto.RowVersion, dto.BalanceIds, dto.Balances, dto.Useds, dto.RowVersions);

        if (!success)
        {
            if (conflict) return Conflict("Someone else updated this employee. Please fetch latest data.");
            return NotFound();
        }

        return NoContent(); // 204 No Content for successful update
    }
}
