using System.ComponentModel.DataAnnotations;

namespace app1.Dtos;

public class CreateVacationTypeDto
{
    [Required]
    public int CompanyId { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Range(0, int.MaxValue, ErrorMessage = "Default balance must be zero or more.")]
    public int DefaultAllowance { get; set; }
}
