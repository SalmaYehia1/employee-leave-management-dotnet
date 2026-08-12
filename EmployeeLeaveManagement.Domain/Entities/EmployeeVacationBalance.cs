namespace EmployeeLeaveManagement.Domain;

public class EmployeeVacationBalance
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public int VacationTypeId { get; set; }
    public VacationType VacationType { get; set; } = null!;
    public int Balance { get; set; }
    public int Used { get; set; }
}