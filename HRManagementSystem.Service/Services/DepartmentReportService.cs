using HRManagementSystem.Domain.Enums;
using HRManagementSystem.Repository.Repositories;
using HRManagementSystem.Service.Interfaces;

namespace HRManagementSystem.Service.Services;

public class DepartmentReportService : IDepartmentReportService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAttendanceService _attendanceService;

    public DepartmentReportService(IUnitOfWork unitOfWork, IAttendanceService attendanceService)
    {
        _unitOfWork = unitOfWork;
        _attendanceService = attendanceService;
    }

    public async Task<DepartmentReportOverview> GetDepartmentReportAsync(
        int departmentId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var department = await _unitOfWork.Departments.GetWithEmployeesAsync(departmentId, cancellationToken)
            ?? throw new InvalidOperationException("Department not found.");

        var team = await _unitOfWork.Employees.GetByDepartmentIdAsync(departmentId, cancellationToken);
        var attendanceRecords = await _attendanceService.GetMonthlyRecordsForDepartmentAsync(
            departmentId,
            year,
            month,
            cancellationToken);
        var leaveRequests = await _unitOfWork.LeaveRequests.GetAllWithEmployeeAsync(cancellationToken);

        var teamLeave = leaveRequests
            .Where(l => l.Employee.DepartmentId == departmentId)
            .ToList();

        var monthStart = new DateOnly(year, month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var completedAttendance = attendanceRecords.Where(r => r.ClockOutAt.HasValue).ToList();

        var employeeRows = team
            .OrderBy(e => e.LastName)
            .ThenBy(e => e.FirstName)
            .Select(employee =>
            {
                var employeeAttendance = completedAttendance
                    .Where(r => r.EmployeeId == employee.Id)
                    .ToList();
                var employeeLeave = teamLeave.Where(l => l.EmployeeId == employee.Id).ToList();
                var approvedDaysThisMonth = employeeLeave
                    .Where(l => l.Status == LeaveStatus.HRApproved
                        && l.StartDate <= monthEnd
                        && l.EndDate >= monthStart)
                    .Sum(l => l.TotalDays);

                return new DepartmentEmployeeReportRow
                {
                    EmployeeNumber = employee.EmployeeNumber,
                    EmployeeName = employee.FullName,
                    IsActive = employee.IsActive,
                    CompletedDays = employeeAttendance.Count,
                    TotalActualHours = employeeAttendance.Sum(r => r.ActualHoursWorked),
                    TotalLateMinutes = employeeAttendance.Sum(r => r.LateMinutes),
                    TotalOvertimeHours = employeeAttendance.Sum(r => r.OvertimeHours),
                    LeaveRequestsTotal = employeeLeave.Count,
                    LeavePendingReview = employeeLeave.Count(l => l.Status == LeaveStatus.Pending),
                    LeaveApprovedDaysThisMonth = approvedDaysThisMonth
                };
            })
            .ToList();

        return new DepartmentReportOverview
        {
            DepartmentId = department.Id,
            DepartmentCode = department.Code,
            DepartmentName = department.Name,
            ManagerName = department.Manager?.FullName ?? "—",
            Year = year,
            Month = month,
            TeamSize = team.Count,
            ActiveTeamMembers = team.Count(e => e.IsActive),
            TotalActualHours = completedAttendance.Sum(r => r.ActualHoursWorked),
            TotalLateMinutes = completedAttendance.Sum(r => r.LateMinutes),
            TotalOvertimeHours = completedAttendance.Sum(r => r.OvertimeHours),
            CompletedAttendanceDays = completedAttendance.Count,
            EmployeesWithAttendance = completedAttendance.Select(r => r.EmployeeId).Distinct().Count(),
            LeavePendingManagerReview = teamLeave.Count(l => l.Status == LeaveStatus.Pending),
            LeavePendingHr = teamLeave.Count(l => l.Status == LeaveStatus.ManagerApproved),
            LeaveApprovedTotal = teamLeave.Count(l => l.Status == LeaveStatus.HRApproved),
            LeaveApprovedDaysThisMonth = teamLeave
                .Where(l => l.Status == LeaveStatus.HRApproved
                    && l.StartDate <= monthEnd
                    && l.EndDate >= monthStart)
                .Sum(l => l.TotalDays),
            Employees = employeeRows
        };
    }
}
