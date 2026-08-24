using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using EmployeeLeaveManagement.Repository;
using EmployeeLeaveManagement.Domain;

namespace EmployeeLeaveManagement.Services
{
    public interface ILeaveAccrualService
    {
        Task ProcessYearlyResetAsync();
    }

    public class LeaveAccrualService : ILeaveAccrualService
    {
        private readonly AppDbContext _context;

        public LeaveAccrualService(AppDbContext context)
        {
            _context = context;
        }

        public async Task ProcessYearlyResetAsync()
        {
            // 1. Fetch all employees with their branch and existing vacation balances in a single query[cite: 1, 3, 11, 20]
            var employees = await _context.Employees
                .Include(e => e.Branch)
                .Include(e => e.VacationBalances)
                .ToListAsync();

            if (!employees.Any()) return;

            // 2. Extract unique company IDs to fetch all related vacation types in ONE trip to the database
            var companyIds = employees.Select(e => e.CompanyId).Distinct().ToList();

            var allVacationTypes = await _context.VacationTypes
                .Where(vt => companyIds.Contains(vt.CompanyId))
                .ToListAsync();

            // 3. Group vacation types by CompanyId into an in-memory dictionary for rapid O(1) lookups
            var vacationTypesByCompany = allVacationTypes
                .GroupBy(vt => vt.CompanyId)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var employee in employees)
            {
                // Fallback to UTC if TimeZoneId is missing or invalid
                TimeZoneInfo branchTimeZone;
                try
                {
                    branchTimeZone = TimeZoneInfo.FindSystemTimeZoneById(employee.Branch?.TimeZoneId ?? "UTC");
                }
                catch (TimeZoneNotFoundException)
                {
                    branchTimeZone = TimeZoneInfo.Utc;
                }

                // Determine the target year based on the branch's current local date/time
                int localCurrentYear = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, branchTimeZone).Year;
                int targetYear = localCurrentYear + 1; // Target next year for the reset

                // 4. Retrieve vacation types safely from memory instead of querying the DB per employee[cite: 20]
                if (vacationTypesByCompany.TryGetValue(employee.CompanyId, out var types))
                {
                    foreach (var type in types)
                    {
                        bool exists = employee.VacationBalances.Any(b => b.VacationTypeId == type.Id && b.Year == targetYear);
                        
                        if (!exists)
                        {
                            _context.EmployeeVacationBalances.Add(new EmployeeVacationBalance
                            {
                                EmployeeId = employee.Id,
                                VacationTypeId = type.Id,
                                Year = targetYear,
                                Balance = type.DefaultAllowance, 
                                Used = 0 
                            });
                        }
                    }
                }
            }

            // 5. Save all queued changes to the database in a single efficient transaction[cite: 20]
            await _context.SaveChangesAsync();
        }
    }
}