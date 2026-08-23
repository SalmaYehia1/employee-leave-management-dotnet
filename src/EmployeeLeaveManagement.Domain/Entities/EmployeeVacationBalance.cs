namespace EmployeeLeaveManagement.Domain;

public class EmployeeVacationBalance
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public int VacationTypeId { get; set; }
    public VacationType VacationType { get; set; } = null!;

    // Which calendar year this balance belongs to, e.g. 2026.
    // Lets last year's used/remaining numbers stay as history
    // instead of being overwritten when a new year's balance is created.
    public int Year { get; set; }

    public int Balance { get; set; }
    public int Used { get; set; }

    // Used by EF Core to detect concurrent changes
    public byte[] RowVersion { get; set; } = null!;
}
