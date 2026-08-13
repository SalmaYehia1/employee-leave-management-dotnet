namespace EmployeeLeaveManagement.Services.Helpers;

public static class VacationDateCalculator
{
    public static int CalculateWorkingDays(DateTime start, DateTime end, HashSet<DayOfWeek> weekendDays)
    {
        int workingDays = 0;
        for (var day = start.Date; day <= end.Date; day = day.AddDays(1))
        {
            if (!weekendDays.Contains(day.DayOfWeek))
                workingDays++;
        }
        return workingDays;
    }
}
