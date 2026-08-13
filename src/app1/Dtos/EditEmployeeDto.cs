using System.ComponentModel.DataAnnotations;

namespace app1.Dtos;

public class EditEmployeeDto
{
    public int Id { get; set; }

    [Required]
    public string FirstName { get; set; } = string.Empty;

    public string MiddleName { get; set; } = string.Empty;

    [Required]
    public string LastName { get; set; } = string.Empty;

    [EmailAddress]
    public string? Email { get; set; }

    [Required]
    public int GenderTypeId { get; set; }

    [Required]
    public DateTime Birthdate { get; set; }

    public string RowVersion { get; set; } = string.Empty;

    public List<int> BalanceIds { get; set; } = new();
    public List<int> Balances { get; set; } = new();
    public List<int> Useds { get; set; } = new();
    public List<string> RowVersions { get; set; } = new();
}
