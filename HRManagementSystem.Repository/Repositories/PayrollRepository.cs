using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Repository.Data;
using Microsoft.EntityFrameworkCore;

namespace HRManagementSystem.Repository.Repositories;

public class PayrollRepository : Repository<PayrollRecord>, IPayrollRepository
{
    public PayrollRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<PayrollRecord?> GetByEmployeeAndPeriodAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
        => await DbSet
            .Include(p => p.Timecard)
            .FirstOrDefaultAsync(p => p.EmployeeId == employeeId && p.Year == year && p.Month == month, cancellationToken);

    public async Task<PayrollRecord?> GetByTimecardIdAsync(int timecardId, CancellationToken cancellationToken = default)
        => await DbSet
            .Include(p => p.Timecard)
            .FirstOrDefaultAsync(p => p.TimecardId == timecardId, cancellationToken);

    public async Task<PayrollRecord?> GetWithDetailsAsync(int id, CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Include(p => p.Employee)
            .ThenInclude(e => e.Department)
            .Include(p => p.Timecard)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PayrollRecord>> GetByEmployeeIdAsync(
        int employeeId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Include(p => p.Timecard)
            .Where(p => p.EmployeeId == employeeId)
            .OrderByDescending(p => p.Year)
            .ThenByDescending(p => p.Month)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PayrollRecord>> GetByPeriodAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Include(p => p.Employee)
            .ThenInclude(e => e.Department)
            .Include(p => p.Timecard)
            .Where(p => p.Year == year && p.Month == month)
            .OrderBy(p => p.Employee.LastName)
            .ThenBy(p => p.Employee.FirstName)
            .ToListAsync(cancellationToken);
}
