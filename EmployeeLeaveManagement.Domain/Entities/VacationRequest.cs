namespace EmployeeLeaveManagement.Domain;

public class VacationRequest
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public int VacationTypeId { get; set; }
    public VacationType VacationType { get; set; } = null!;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int DaysRequested { get; set; }
    public VacationRequestStatus Status { get; set; } = VacationRequestStatus.Approved;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public enum VacationRequestStatus { Pending, Approved, Rejected }