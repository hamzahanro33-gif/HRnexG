using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Domain.Enums;
using HRManagementSystem.Repository.Repositories;

namespace HRManagementSystem.Service.Services;

public class LeaveRequestService : Interfaces.ILeaveRequestService
{
    private readonly IUnitOfWork _unitOfWork;

    public LeaveRequestService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<LeaveRequest> SubmitAsync(
        int employeeId,
        LeaveType leaveType,
        DateOnly startDate,
        DateOnly endDate,
        string reason,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(leaveType))
        {
            throw new InvalidOperationException("Select a valid leave type.");
        }

        if (endDate < startDate)
        {
            throw new InvalidOperationException("End date cannot be before start date.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new InvalidOperationException("A reason is required for leave requests.");
        }

        var employee = await _unitOfWork.Employees.GetByIdAsync(employeeId, cancellationToken)
            ?? throw new InvalidOperationException("Employee not found.");

        if (!employee.IsActive)
        {
            throw new InvalidOperationException("Inactive employees cannot submit leave requests.");
        }

        var totalDays = endDate.DayNumber - startDate.DayNumber + 1;

        var existingRequests = await _unitOfWork.LeaveRequests.GetByEmployeeIdAsync(employeeId, cancellationToken);
        var reservedDays = existingRequests
            .Where(r => r.LeaveType == leaveType && r.Status is LeaveStatus.Pending or LeaveStatus.ManagerApproved)
            .Sum(r => r.TotalDays);

        if (leaveType == LeaveType.Annual && totalDays + reservedDays > employee.AnnualLeaveBalance)
        {
            throw new InvalidOperationException("Requested days exceed annual leave balance.");
        }

        if (leaveType == LeaveType.Sick && totalDays + reservedDays > employee.SickLeaveBalance)
        {
            throw new InvalidOperationException("Requested days exceed sick leave balance.");
        }

        var hasOverlap = await _unitOfWork.LeaveRequests.HasOverlappingRequestAsync(
            employeeId,
            startDate,
            endDate,
            cancellationToken: cancellationToken);

        if (hasOverlap)
        {
            throw new InvalidOperationException("The requested dates overlap with an existing leave request.");
        }

        var request = new LeaveRequest
        {
            EmployeeId = employeeId,
            LeaveType = leaveType,
            StartDate = startDate,
            EndDate = endDate,
            TotalDays = totalDays,
            Reason = reason.Trim(),
            Status = LeaveStatus.Pending,
            SubmittedAt = DateTime.UtcNow
        };

        await _unitOfWork.LeaveRequests.AddAsync(request, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return request;
    }

    public async Task<LeaveRequest> ApproveByManagerAsync(
        int requestId,
        int managerEmployeeId,
        string? comments,
        CancellationToken cancellationToken = default)
    {
        var request = await _unitOfWork.LeaveRequests.GetByIdWithDetailsAsync(requestId, cancellationToken)
            ?? throw new InvalidOperationException("Leave request not found.");

        if (request.Status != LeaveStatus.Pending)
        {
            throw new InvalidOperationException("Only pending requests can be approved by a manager.");
        }

        await EnsureManagerScopeAsync(request, managerEmployeeId, cancellationToken);

        request.Status = LeaveStatus.ManagerApproved;
        request.ManagerReviewedById = managerEmployeeId;
        request.ManagerReviewedAt = DateTime.UtcNow;
        request.ManagerComments = comments?.Trim();
        request.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.LeaveRequests.Update(request);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return request;
    }

    public async Task<LeaveRequest> ApproveByHRAsync(
        int requestId,
        int hrEmployeeId,
        string? comments,
        CancellationToken cancellationToken = default)
    {
        var request = await _unitOfWork.LeaveRequests.GetByIdWithDetailsAsync(requestId, cancellationToken)
            ?? throw new InvalidOperationException("Leave request not found.");

        if (request.Status != LeaveStatus.ManagerApproved)
        {
            throw new InvalidOperationException("Only manager-approved requests can be finalized by HR.");
        }

        request.Status = LeaveStatus.HRApproved;
        request.HRReviewedById = hrEmployeeId;
        request.HRReviewedAt = DateTime.UtcNow;
        request.HRComments = comments?.Trim();
        request.UpdatedAt = DateTime.UtcNow;

        var employee = await _unitOfWork.Employees.GetByIdAsync(request.EmployeeId, cancellationToken)
            ?? throw new InvalidOperationException("Employee not found.");

        if (request.LeaveType == LeaveType.Annual)
        {
            if (request.TotalDays > employee.AnnualLeaveBalance)
            {
                throw new InvalidOperationException("This request exceeds the employee's remaining annual leave balance.");
            }
            employee.AnnualLeaveBalance -= request.TotalDays;
        }
        else if (request.LeaveType == LeaveType.Sick)
        {
            if (request.TotalDays > employee.SickLeaveBalance)
            {
                throw new InvalidOperationException("This request exceeds the employee's remaining sick leave balance.");
            }
            employee.SickLeaveBalance -= request.TotalDays;
        }

        employee.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Employees.Update(employee);
        _unitOfWork.LeaveRequests.Update(request);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return request;
    }

    public async Task<LeaveRequest> RejectAsync(
        int requestId,
        int reviewerEmployeeId,
        string comments,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(comments))
        {
            throw new InvalidOperationException("Rejection comments are required.");
        }

        var request = await _unitOfWork.LeaveRequests.GetByIdWithDetailsAsync(requestId, cancellationToken)
            ?? throw new InvalidOperationException("Leave request not found.");

        if (request.Status is LeaveStatus.HRApproved or LeaveStatus.Rejected or LeaveStatus.Cancelled)
        {
            throw new InvalidOperationException("This leave request can no longer be rejected.");
        }

        if (request.Status == LeaveStatus.Pending)
        {
            await EnsureManagerScopeAsync(request, reviewerEmployeeId, cancellationToken);
        }

        var wasPending = request.Status == LeaveStatus.Pending;
        request.Status = LeaveStatus.Rejected;
        request.UpdatedAt = DateTime.UtcNow;

        if (wasPending)
        {
            request.ManagerReviewedById = reviewerEmployeeId;
            request.ManagerReviewedAt = DateTime.UtcNow;
            request.ManagerComments = comments.Trim();
        }
        else
        {
            request.HRReviewedById = reviewerEmployeeId;
            request.HRReviewedAt = DateTime.UtcNow;
            request.HRComments = comments.Trim();
        }

        _unitOfWork.LeaveRequests.Update(request);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return request;
    }

    public async Task<LeaveRequest> CancelAsync(
        int requestId,
        int employeeId,
        CancellationToken cancellationToken = default)
    {
        var request = await _unitOfWork.LeaveRequests.GetByIdAsync(requestId, cancellationToken)
            ?? throw new InvalidOperationException("Leave request not found.");

        if (request.EmployeeId != employeeId)
        {
            throw new InvalidOperationException("You can only cancel your own leave requests.");
        }

        if (request.Status != LeaveStatus.Pending)
        {
            throw new InvalidOperationException("Only pending requests can be cancelled.");
        }

        request.Status = LeaveStatus.Cancelled;
        request.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.LeaveRequests.Update(request);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return request;
    }

    public Task<IReadOnlyList<LeaveRequest>> GetByEmployeeIdAsync(
        int employeeId,
        CancellationToken cancellationToken = default)
        => _unitOfWork.LeaveRequests.GetByEmployeeIdAsync(employeeId, cancellationToken);

    public Task<IReadOnlyList<LeaveRequest>> GetPendingForManagerAsync(
        int managerEmployeeId,
        CancellationToken cancellationToken = default)
        => _unitOfWork.LeaveRequests.GetPendingForManagerAsync(managerEmployeeId, cancellationToken);

    public Task<IReadOnlyList<LeaveRequest>> GetPendingForHRAsync(
        CancellationToken cancellationToken = default)
        => _unitOfWork.LeaveRequests.GetPendingForHRAsync(cancellationToken);

    private async Task EnsureManagerScopeAsync(
        LeaveRequest request,
        int managerEmployeeId,
        CancellationToken cancellationToken)
    {
        var employee = await _unitOfWork.Employees.GetWithDepartmentAsync(request.EmployeeId, cancellationToken)
            ?? throw new InvalidOperationException("Employee not found.");

        if (employee.Department.ManagerId != managerEmployeeId)
        {
            throw new InvalidOperationException("You are not authorized to review leave for this employee.");
        }
    }
}
