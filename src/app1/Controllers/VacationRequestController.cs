using Microsoft.AspNetCore.Mvc;
using EmployeeLeaveManagement.Services;
using app1.Dtos;

namespace app1.Controllers;

[ApiController]
[Route("api/[controller]")]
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

        var (success, error) = await _vacationRequestService.AddVacationRequestAsync(
            dto.EmployeeId, dto.VacationTypeId, dto.StartDate, dto.EndDate);

        if (!success) return BadRequest(error ?? "Request failed.");

        return Ok(new { message = "Vacation request added successfully." });
    }

    [HttpGet("types")]
    public async Task<IActionResult> GetVacationTypes([FromQuery] int companyId)
    {
        var types = await _vacationRequestService.GetAllVacationTypesAsync(companyId);
        return Ok(types);
    }

    [HttpPost("types")]
    public async Task<IActionResult> CreateVacationType([FromBody] CreateVacationTypeDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        await _vacationRequestService.AddVacationTypeAsync(dto.CompanyId, dto.Name, dto.DefaultAllowance);
        return Ok(new { message = "Vacation type created." });
    }

    [HttpPut("types/{id}")]
    public async Task<IActionResult> EditVacationType(int id, [FromBody] EditVacationTypeDto dto)
    {
        if (id != dto.Id) return BadRequest("ID mismatch.");
        if (!ModelState.IsValid) return BadRequest(ModelState);

        await _vacationRequestService.UpdateVacationTypeAsync(dto.Id, dto.Name, dto.DefaultAllowance);
        return NoContent();
    }
}
