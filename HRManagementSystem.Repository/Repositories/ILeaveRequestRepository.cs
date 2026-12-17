using HRManagementSystem.Domain.Entities;

namespace HRManagementSystem.Repository.Repositories;

public interface ILeaveRequestRepository : IRepository<LeaveRequest>
{
    Task<bool> HasOverlappingRequestAsync(
        int employeeId,
        DateOnly startDate,
        DateOnly endDate,
        int? excludeRequestId = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LeaveRequest>> GetPendingForManagerAsync(
        int managerEmployeeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LeaveRequest>> GetPendingForHRAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LeaveRequest>> GetByEmployeeIdAsync(
        int employeeId,
        CancellationToken cancellationToken = default);

    Task<LeaveRequest?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LeaveRequest>> GetAllWithEmployeeAsync(CancellationToken cancellationToken = default);
}
