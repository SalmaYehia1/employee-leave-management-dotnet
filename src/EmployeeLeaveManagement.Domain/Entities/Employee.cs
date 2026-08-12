namespace EmployeeLeaveManagement.Domain;

public class Employee
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    public string MiddleName { get; set; } = string.Empty; 
                                                        
    public string? Email { get; set; } // optional
    public int GenderTypeId { get; set; }
    public GenderType GenderType { get; set; } = null!;
    public DateTime Birthdate { get; set; } // required

    public string FullName => $"{FirstName} {MiddleName} {LastName}"; // computed, not persisted

    public ICollection<EmployeeVacationBalance> VacationBalances { get; set; } = new List<EmployeeVacationBalance>();
    public ICollection<VacationRequest> VacationRequests { get; set; } = new List<VacationRequest>();
}

