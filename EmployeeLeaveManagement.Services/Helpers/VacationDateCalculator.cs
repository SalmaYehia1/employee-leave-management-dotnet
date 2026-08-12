namespace EmployeeLeaveManagement.Services.Helpers;

public static class VacationDateCalculator
{
    public static int CalculateWorkingDays(DateTime start, DateTime end)
    {
        int workingDays = 0;
        for (var day = start.Date; day <= end.Date; day = day.AddDays(1))
        {
            if (day.DayOfWeek != DayOfWeek.Friday && day.DayOfWeek != DayOfWeek.Saturday)
                workingDays++;
        }
        return workingDays;
    }
}
