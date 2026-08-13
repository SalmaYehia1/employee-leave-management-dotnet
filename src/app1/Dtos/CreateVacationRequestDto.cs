using System.ComponentModel.DataAnnotations;

namespace app1.Dtos;

public class CreateVacationRequestDto
{
    [Required]
    public int EmployeeId { get; set; }

    [Required]
    public int VacationTypeId { get; set; }

    [Required]
    public DateTime StartDate { get; set; }

    [Required]
    public DateTime EndDate { get; set; }
}
