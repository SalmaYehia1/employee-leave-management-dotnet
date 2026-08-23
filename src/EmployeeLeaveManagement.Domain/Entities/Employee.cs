namespace EmployeeLeaveManagement.Domain;

public class Employee
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string MiddleName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public int GenderTypeId { get; set; }
    public GenderType GenderType { get; set; } = null!;
    public DateTime Birthdate { get; set; }
    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public string? ProfileSummary { get; set; }
    public int BranchId { get; set; }
    public Branch Branch { get; set; } = null!;

    public string FullName => $"{FirstName} {MiddleName} {LastName}";
    public byte[] RowVersion { get; set; } = null!;

    public ICollection<EmployeeVacationBalance> VacationBalances { get; set; } = new List<EmployeeVacationBalance>();
    public ICollection<VacationRequest> VacationRequests { get; set; } = new List<VacationRequest>();
}
