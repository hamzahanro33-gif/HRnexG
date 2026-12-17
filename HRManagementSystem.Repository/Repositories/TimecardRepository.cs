using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Repository.Data;
using Microsoft.EntityFrameworkCore;

namespace HRManagementSystem.Repository.Repositories;

public class TimecardRepository : Repository<Timecard>, ITimecardRepository
{
    public TimecardRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Timecard?> GetByEmployeeAndPeriodAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
        => await DbSet
            .FirstOrDefaultAsync(t => t.EmployeeId == employeeId && t.Year == year && t.Month == month, cancellationToken);

    public async Task<Timecard?> GetWithDetailsAsync(int id, CancellationToken cancellationToken = default)
        => await DbSet
            .Include(t => t.AttendanceRecords)
            .Include(t => t.PayrollRecord)
            .Include(t => t.Employee)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Timecard>> GetByPeriodWithDetailsAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Include(t => t.Employee)
            .ThenInclude(e => e.Department)
            .Include(t => t.PayrollRecord)
            .Where(t => t.Year == year && t.Month == month)
            .OrderBy(t => t.Employee.LastName)
            .ThenBy(t => t.Employee.FirstName)
            .ToListAsync(cancellationToken);
}
