namespace EmployeeLeaveManagement.Domain;

public class VacationRequest
{
    public int Id { get; set; }

    // Employee
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    // Vacation type
    public int VacationTypeId { get; set; }
    public VacationType VacationType { get; set; } = null!;

    // Vacation dates
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int DaysRequested { get; set; }

      public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}