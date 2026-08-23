using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using EmployeeLeaveManagement.Services;
using app1.Dtos;
using app1.Extensions;

namespace app1.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EmployeeController : ControllerBase
{
    private readonly IEmployeeService _employeeService;

    public EmployeeController(IEmployeeService employeeService)
    {
        _employeeService = employeeService;
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAll([FromQuery] string? searchTerm)
    {
        var companyId = User.GetCompanyId();
        var employees = string.IsNullOrWhiteSpace(searchTerm)
            ? await _employeeService.GetAllAsync(companyId)
            : await _employeeService.SearchEmployeesAsync(searchTerm, companyId);

        return Ok(employees);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var companyId = User.GetCompanyId();

        if (!User.IsAdmin() && User.GetEmployeeId() != id)
            return Forbid();

        var employee = await _employeeService.GetByIdAsync(id, companyId);
        if (employee == null) return NotFound();
        return Ok(employee);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] CreateEmployeeDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var companyId = User.GetCompanyId();
        var employee = await _employeeService.CreateEmployeeAsync(
            companyId, dto.FirstName, dto.MiddleName, dto.LastName, dto.Email, dto.GenderTypeId, dto.Birthdate);

        return CreatedAtAction(nameof(GetById), new { id = employee.Id }, employee);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, [FromBody] EditEmployeeDto dto)
    {
        if (id != dto.Id) return BadRequest("ID mismatch in request.");
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var companyId = User.GetCompanyId();
        var (success, conflict) = await _employeeService.UpdateEmployeeWithBalancesAsync(
            dto.Id, companyId, dto.FirstName, dto.MiddleName, dto.LastName, dto.Email,
            dto.GenderTypeId, dto.Birthdate, dto.RowVersion,
            dto.BalanceIds, dto.Balances, dto.Useds, dto.RowVersions);

        if (!success)
        {
            if (conflict) return Conflict("Someone else updated this employee. Please fetch latest data.");
            return NotFound();
        }

        return NoContent();
    }
}
