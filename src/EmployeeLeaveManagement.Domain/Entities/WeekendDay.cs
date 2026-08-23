namespace EmployeeLeaveManagement.Domain;

public class WeekendDay
{
    public int Id { get; set; }
    public string DayName { get; set; } = string.Empty;
    public int BranchId { get; set; }
    public Branch Branch { get; set; } = null!;
}
