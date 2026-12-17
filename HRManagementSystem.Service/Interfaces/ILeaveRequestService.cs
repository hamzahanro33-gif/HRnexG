using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Domain.Enums;

namespace HRManagementSystem.Service.Interfaces;

public interface ILeaveRequestService
{
    Task<LeaveRequest> SubmitAsync(
        int employeeId,
        LeaveType leaveType,
        DateOnly startDate,
        DateOnly endDate,
        string reason,
        CancellationToken cancellationToken = default);

    Task<LeaveRequest> ApproveByManagerAsync(
        int requestId,
        int managerEmployeeId,
        string? comments,
        CancellationToken cancellationToken = default);

    Task<LeaveRequest> ApproveByHRAsync(
        int requestId,
        int hrEmployeeId,
        string? comments,
        CancellationToken cancellationToken = default);

    Task<LeaveRequest> RejectAsync(
        int requestId,
        int reviewerEmployeeId,
        string comments,
        CancellationToken cancellationToken = default);

    Task<LeaveRequest> CancelAsync(
        int requestId,
        int employeeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LeaveRequest>> GetByEmployeeIdAsync(
        int employeeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LeaveRequest>> GetPendingForManagerAsync(
        int managerEmployeeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LeaveRequest>> GetPendingForHRAsync(
        CancellationToken cancellationToken = default);
}
