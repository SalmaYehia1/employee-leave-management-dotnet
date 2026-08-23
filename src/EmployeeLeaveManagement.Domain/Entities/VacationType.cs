
namespace EmployeeLeaveManagement.Domain;

public class VacationType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DefaultAllowance { get; set; }
    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;
    public ICollection<EmployeeVacationBalance> EmployeeBalances { get; set; } = new List<EmployeeVacationBalance>();
    public ICollection<VacationRequest> VacationRequests { get; set; } = new List<VacationRequest>();
}