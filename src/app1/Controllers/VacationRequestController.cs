using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using EmployeeLeaveManagement.Services;
using app1.Dtos;
using app1.Extensions;

namespace app1.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class VacationRequestController : ControllerBase
{
    private readonly IVacationRequestService _vacationRequestService;

    public VacationRequestController(IVacationRequestService vacationRequestService)
    {
        _vacationRequestService = vacationRequestService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateRequest([FromBody] CreateVacationRequestDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var companyId = User.GetCompanyId();

        if (!User.IsAdmin() && User.GetEmployeeId() != dto.EmployeeId)
            return Forbid();

        var (success, error) = await _vacationRequestService.AddVacationRequestAsync(
            dto.EmployeeId, dto.VacationTypeId, dto.StartDate, dto.EndDate, companyId);

        if (!success) return BadRequest(error ?? "Request failed.");

        return Ok(new { message = "Vacation request added successfully." });
    }

    [HttpGet("types")]
    public async Task<IActionResult> GetVacationTypes()
    {
        var companyId = User.GetCompanyId();
        var types = await _vacationRequestService.GetAllVacationTypesAsync(companyId);
        return Ok(types);
    }

    [HttpPost("types")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateVacationType([FromBody] CreateVacationTypeDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var companyId = User.GetCompanyId();
        await _vacationRequestService.AddVacationTypeAsync(companyId, dto.Name, dto.DefaultAllowance);
        return Ok(new { message = "Vacation type created." });
    }

    [HttpPut("types/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> EditVacationType(int id, [FromBody] EditVacationTypeDto dto)
    {
        if (id != dto.Id) return BadRequest("ID mismatch.");
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var companyId = User.GetCompanyId();
        var type = await _vacationRequestService.GetVacationTypeByIdAsync(dto.Id);
        if (type == null || type.CompanyId != companyId) return NotFound();

        await _vacationRequestService.UpdateVacationTypeAsync(dto.Id, dto.Name, dto.DefaultAllowance);
        return NoContent();
    }
}
