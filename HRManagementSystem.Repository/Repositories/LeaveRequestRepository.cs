using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Domain.Enums;
using HRManagementSystem.Repository.Data;
using Microsoft.EntityFrameworkCore;

namespace HRManagementSystem.Repository.Repositories;

public class LeaveRequestRepository : Repository<LeaveRequest>, ILeaveRequestRepository
{
    public LeaveRequestRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<bool> HasOverlappingRequestAsync(
        int employeeId,
        DateOnly startDate,
        DateOnly endDate,
        int? excludeRequestId = null,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet.Where(l =>
            l.EmployeeId == employeeId
            && l.Status != LeaveStatus.Rejected
            && l.Status != LeaveStatus.Cancelled
            && l.StartDate <= endDate
            && l.EndDate >= startDate);

        if (excludeRequestId.HasValue)
        {
            query = query.Where(l => l.Id != excludeRequestId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LeaveRequest>> GetPendingForManagerAsync(
        int managerEmployeeId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Include(l => l.Employee)
            .ThenInclude(e => e.Department)
            .Where(l => l.Status == LeaveStatus.Pending
                && l.Employee.Department.ManagerId == managerEmployeeId)
            .OrderBy(l => l.SubmittedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LeaveRequest>> GetPendingForHRAsync(CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Include(l => l.Employee)
            .ThenInclude(e => e.Department)
            .Where(l => l.Status == LeaveStatus.ManagerApproved)
            .OrderBy(l => l.SubmittedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LeaveRequest>> GetByEmployeeIdAsync(
        int employeeId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Where(l => l.EmployeeId == employeeId)
            .OrderByDescending(l => l.SubmittedAt)
            .ToListAsync(cancellationToken);

    public async Task<LeaveRequest?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
        => await DbSet
            .Include(l => l.Employee)
            .ThenInclude(e => e.Department)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public async Task<IReadOnlyList<LeaveRequest>> GetAllWithEmployeeAsync(CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Include(l => l.Employee)
            .ThenInclude(e => e.Department)
            .OrderByDescending(l => l.SubmittedAt)
            .ToListAsync(cancellationToken);
}
