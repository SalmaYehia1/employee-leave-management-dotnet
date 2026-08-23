namespace EmployeeLeaveManagement.Domain;

public class WeekendDay
{
    public int Id { get; set; }
    public string DayName { get; set; } = string.Empty; // "Friday", "Saturday", etc.
        public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;
}

