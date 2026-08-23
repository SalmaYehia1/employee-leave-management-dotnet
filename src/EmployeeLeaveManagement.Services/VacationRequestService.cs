using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using EmployeeLeaveManagement.Domain;
using EmployeeLeaveManagement.Repository;

namespace EmployeeLeaveManagement.Services
{
    public class VacationRequestService : IVacationRequestService
    {
        private readonly AppDbContext _context;

        public VacationRequestService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<VacationType>> GetAllVacationTypesAsync(int companyId)
        {
            return await _context.VacationTypes
                .Where(vt => vt.CompanyId == companyId)
                .ToListAsync();
        }

        public async Task<VacationType?> GetVacationTypeByIdAsync(int id)
        {
            return await _context.VacationTypes.FindAsync(id);
        }

        public async Task AddVacationTypeAsync(int companyId, string name, int defaultAllowance)
        {
            var vt = new VacationType
            {
                CompanyId = companyId,
                Name = name,
                DefaultAllowance = defaultAllowance
            };
            _context.VacationTypes.Add(vt);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateVacationTypeAsync(int id, string name, int defaultAllowance)
        {
            var vt = await _context.VacationTypes.FindAsync(id);
            if (vt != null)
            {
                vt.Name = name;
                vt.DefaultAllowance = defaultAllowance;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<List<string>> GetWeekendDaysAsync(int companyId)
        {
            return await _context.WeekendDays
                .Select(w => w.DayName)
                .Distinct()
                .ToListAsync();
        }

        public async Task UpdateWeekendDaysAsync(int companyId, List<string> dayNames)
        {
            // Handled via Branch settings controller
            await Task.CompletedTask;
        }

        public async Task<(bool Success, string? Error)> AddVacationRequestAsync(int employeeId, int vacationTypeId, DateTime start, DateTime end, int companyId)
        {
            var employee = await _context.Employees
                .Include(e => e.Branch)
                .FirstOrDefaultAsync(e => e.Id == employeeId && e.CompanyId == companyId);

            if (employee == null)
                return (false, "Employee not found in your company.");

            if (end < start)
                return (false, "End date cannot be earlier than start date.");

            var vacationType = await _context.VacationTypes
                .FirstOrDefaultAsync(vt => vt.Id == vacationTypeId && vt.CompanyId == companyId);

            if (vacationType == null)
                return (false, "Invalid vacation type.");

            var currentYear = DateTime.UtcNow.Year;
            var balance = await _context.EmployeeVacationBalances
                .FirstOrDefaultAsync(b => b.EmployeeId == employeeId && b.VacationTypeId == vacationTypeId && b.Year == currentYear);

            if (balance == null)
                return (false, "No balance found for this vacation type.");

            // Calculate working days excluding branch-specific weekends
            var weekendDays = await _context.WeekendDays
                .Where(w => w.BranchId == employee.BranchId)
                .Select(w => w.DayName)
                .ToListAsync();

            int workingDaysCount = 0;
            for (var date = start.Date; date <= end.Date; date = date.AddDays(1))
            {
                var dayName = date.DayOfWeek.ToString();
                if (!weekendDays.Contains(dayName))
                {
                    workingDaysCount++;
                }
            }

            if (workingDaysCount <= 0)
                return (false, "Selected dates fall entirely on weekends.");

            // Re-check under a retry loop using the RowVersion concurrency token,
            // so two near-simultaneous requests can't both pass the balance check
            // and overdraw it.
            for (int attempt = 0; attempt < 3; attempt++)
            {
                if ((balance.Balance - balance.Used) < workingDaysCount)
                    return (false, "Insufficient vacation balance.");

                balance.Used += workingDaysCount;

                var request = new VacationRequest
                {
                    EmployeeId = employeeId,
                    VacationTypeId = vacationTypeId,
                    StartDate = start,
                    EndDate = end,
                    CreatedAt = DateTime.UtcNow
                };

                _context.VacationRequests.Add(request);

                try
                {
                    await _context.SaveChangesAsync();
                    return (true, null);
                }
                catch (DbUpdateConcurrencyException)
                {
                    // Someone else updated this balance between our read and our save.
                    // Reload the real current values and retry the check.
                    _context.Entry(balance).State = EntityState.Detached;
                    _context.Entry(request).State = EntityState.Detached;

                    balance = await _context.EmployeeVacationBalances
                        .FirstOrDefaultAsync(b => b.EmployeeId == employeeId && b.VacationTypeId == vacationTypeId && b.Year == currentYear);

                    if (balance == null)
                        return (false, "Balance record no longer exists.");
                }
            }

            return (false, "Could not process request due to concurrent updates. Please try again.");
        }

        public async Task CreateYearlyBalancesAsync(int year)
        {
            var vacationTypes = await _context.VacationTypes.ToListAsync();

            foreach (var vacationType in vacationTypes)
            {
                var employeeIds = await _context.Employees
                    .Where(e => e.CompanyId == vacationType.CompanyId)
                    .Select(e => e.Id)
                    .ToListAsync();

                var existingEmployeeIds = await _context.EmployeeVacationBalances
                    .Where(b => b.VacationTypeId == vacationType.Id && b.Year == year)
                    .Select(b => b.EmployeeId)
                    .ToListAsync();

                var missingEmployeeIds = employeeIds.Except(existingEmployeeIds).ToList();

                foreach (var employeeId in missingEmployeeIds)
                {
                    _context.EmployeeVacationBalances.Add(new EmployeeVacationBalance
                    {
                        EmployeeId = employeeId,
                        VacationTypeId = vacationType.Id,
                        Year = year,
                        Balance = vacationType.DefaultAllowance,
                        Used = 0
                    });
                }
            }

            await _context.SaveChangesAsync();
        }
    }
}