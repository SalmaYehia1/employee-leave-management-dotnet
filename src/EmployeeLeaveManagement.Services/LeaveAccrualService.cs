using System;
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
            // Automatically target next year (or test with 2027)
            int targetYear = DateTime.Now.Year + 1; 

            var employees = await _context.Employees
                .Include(e => e.VacationBalances)
                .ToListAsync();

            foreach (var employee in employees)
            {
                var types = await _context.VacationTypes
                    .Where(vt => vt.CompanyId == employee.CompanyId)
                    .ToListAsync();

                foreach (var type in types)
                {
                    // Check if the target year already has a balance record
                    bool exists = employee.VacationBalances.Any(b => b.VacationTypeId == type.Id && b.Year == targetYear);
                    
                    if (!exists)
                    {
                        _context.EmployeeVacationBalances.Add(new EmployeeVacationBalance
                        {
                            EmployeeId = employee.Id,
                            VacationTypeId = type.Id,
                            Year = targetYear,
                            Balance = type.DefaultAllowance, // Fresh balance allocation
                            Used = 0 // Starts at 0 for the new year
                        });
                    }
                }
            }

            await _context.SaveChangesAsync();
        }
    }
}