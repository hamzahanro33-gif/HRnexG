using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Repository.Data;
using Microsoft.EntityFrameworkCore;

namespace HRManagementSystem.Repository.Repositories;

public class AttendanceRepository : Repository<AttendanceRecord>, IAttendanceRepository
{
    public AttendanceRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<AttendanceRecord?> GetOpenSessionAsync(int employeeId, CancellationToken cancellationToken = default)
        => await DbSet
            .FirstOrDefaultAsync(
                a => a.EmployeeId == employeeId && a.ClockInAt != null && a.ClockOutAt == null,
                cancellationToken);

    public async Task<AttendanceRecord?> GetByWorkDateAsync(
        int employeeId,
        DateOnly workDate,
        CancellationToken cancellationToken = default)
        => await DbSet
            .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.WorkDate == workDate, cancellationToken);

    public async Task<IReadOnlyList<AttendanceRecord>> GetByEmployeeAndMonthAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        return await DbSet
            .AsNoTracking()
            .Where(a => a.EmployeeId == employeeId && a.WorkDate >= start && a.WorkDate <= end)
            .OrderBy(a => a.WorkDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AttendanceRecord>> GetTrackedByEmployeeAndMonthAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        return await DbSet
            .Where(a => a.EmployeeId == employeeId && a.WorkDate >= start && a.WorkDate <= end)
            .OrderBy(a => a.WorkDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AttendanceRecord>> GetByMonthWithEmployeesAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        return await DbSet
            .AsNoTracking()
            .Include(a => a.Employee)
            .ThenInclude(e => e.Department)
            .Where(a => a.WorkDate >= start && a.WorkDate <= end)
            .OrderBy(a => a.Employee.LastName)
            .ThenBy(a => a.Employee.FirstName)
            .ThenBy(a => a.WorkDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AttendanceRecord>> GetByMonthForDepartmentAsync(
        int departmentId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        return await DbSet
            .AsNoTracking()
            .Include(a => a.Employee)
            .ThenInclude(e => e.Department)
            .Where(a => a.Employee.DepartmentId == departmentId
                && a.WorkDate >= start
                && a.WorkDate <= end)
            .OrderBy(a => a.Employee.LastName)
            .ThenBy(a => a.Employee.FirstName)
            .ThenBy(a => a.WorkDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AttendanceRecord>> GetUnassignedForMonthAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        return await DbSet
            .Where(a => a.EmployeeId == employeeId
                && a.WorkDate >= start
                && a.WorkDate <= end
                && a.TimecardId == null)
            .OrderBy(a => a.WorkDate)
            .ToListAsync(cancellationToken);
    }
}
