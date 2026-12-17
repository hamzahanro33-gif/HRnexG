using HRManagementSystem.Domain.Enums;
using HRManagementSystem.Repository.Repositories;
using HRManagementSystem.Service.Interfaces;

namespace HRManagementSystem.Service.Services;

public class ReportService : IReportService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAttendanceService _attendanceService;
    private readonly IPayrollService _payrollService;

    public ReportService(
        IUnitOfWork unitOfWork,
        IAttendanceService attendanceService,
        IPayrollService payrollService)
    {
        _unitOfWork = unitOfWork;
        _attendanceService = attendanceService;
        _payrollService = payrollService;
    }

    public async Task<SystemReportOverview> GetSystemOverviewAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var employees = await _unitOfWork.Employees.GetAllWithDepartmentAsync(cancellationToken);
        var departments = await _unitOfWork.Departments.GetAllWithManagerAsync(cancellationToken);
        var leaveRequests = await _unitOfWork.LeaveRequests.GetAllWithEmployeeAsync(cancellationToken);
        var attendanceRecords = await _attendanceService.GetMonthlyRecordsForHrAsync(year, month, cancellationToken);
        var payrollOverview = await _payrollService.GetHrPeriodOverviewAsync(year, month, cancellationToken);
        var recentPayroll = await _unitOfWork.PayrollRecords.GetByPeriodAsync(year, month, cancellationToken);

        var completedAttendance = attendanceRecords.Where(r => r.ClockOutAt.HasValue).ToList();
        var monthStart = new DateOnly(year, month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        var approvedLeaveThisMonth = leaveRequests
            .Where(l => l.Status == LeaveStatus.HRApproved
                && l.StartDate <= monthEnd
                && l.EndDate >= monthStart)
            .Sum(l => l.TotalDays);

        return new SystemReportOverview
        {
            Year = year,
            Month = month,
            Workforce = new WorkforceReportSummary
            {
                TotalEmployees = employees.Count,
                ActiveEmployees = employees.Count(e => e.IsActive),
                InactiveEmployees = employees.Count(e => !e.IsActive)
            },
            Leave = new LeaveReportSummary
            {
                PendingManagerReview = leaveRequests.Count(l => l.Status == LeaveStatus.Pending),
                PendingHrApproval = leaveRequests.Count(l => l.Status == LeaveStatus.ManagerApproved),
                HrApproved = leaveRequests.Count(l => l.Status == LeaveStatus.HRApproved),
                Rejected = leaveRequests.Count(l => l.Status == LeaveStatus.Rejected),
                Cancelled = leaveRequests.Count(l => l.Status == LeaveStatus.Cancelled),
                TotalRequests = leaveRequests.Count,
                ApprovedDaysThisMonth = approvedLeaveThisMonth
            },
            Attendance = new AttendanceReportSummary
            {
                TotalActualHours = completedAttendance.Sum(r => r.ActualHoursWorked),
                TotalLateMinutes = completedAttendance.Sum(r => r.LateMinutes),
                TotalOvertimeHours = completedAttendance.Sum(r => r.OvertimeHours),
                CompletedDays = completedAttendance.Count,
                EmployeesWithAttendance = completedAttendance.Select(r => r.EmployeeId).Distinct().Count()
            },
            Payroll = new PayrollReportSummary
            {
                DraftTimecards = payrollOverview.DraftTimecards,
                FinalizedWithoutPayroll = payrollOverview.FinalizedWithoutPayroll,
                ProcessedPayrolls = payrollOverview.ProcessedPayrolls,
                TotalNetPayroll = payrollOverview.TotalNetPayroll
            },
            Departments = departments
                .OrderBy(d => d.Name)
                .Select(d => new DepartmentReportRow
                {
                    Code = d.Code,
                    Name = d.Name,
                    ManagerName = d.Manager?.FullName ?? "—",
                    EmployeeCount = employees.Count(e => e.DepartmentId == d.Id),
                    ActiveEmployeeCount = employees.Count(e => e.DepartmentId == d.Id && e.IsActive),
                    IsActive = d.IsActive
                })
                .ToList(),
            RecentActivity = BuildRecentActivity(leaveRequests, employees, recentPayroll)
        };
    }

    private static IReadOnlyList<RecentActivityItem> BuildRecentActivity(
        IReadOnlyList<Domain.Entities.LeaveRequest> leaveRequests,
        IReadOnlyList<Domain.Entities.Employee> employees,
        IReadOnlyList<Domain.Entities.PayrollRecord> payrollRecords)
    {
        var items = new List<RecentActivityItem>();

        items.AddRange(leaveRequests
            .Take(6)
            .Select(l => new RecentActivityItem
            {
                OccurredAt = l.SubmittedAt,
                Category = "Leave",
                Description = $"{l.Employee.FullName} submitted {l.LeaveType} leave ({l.Status})"
            }));

        items.AddRange(payrollRecords
            .Where(p => p.ProcessedAt.HasValue)
            .OrderByDescending(p => p.ProcessedAt)
            .Take(4)
            .Select(p => new RecentActivityItem
            {
                OccurredAt = p.ProcessedAt!.Value,
                Category = "Payroll",
                Description = $"Payroll processed for {p.Employee.FullName}: {p.NetSalary:C}"
            }));

        items.AddRange(employees
            .OrderByDescending(e => e.CreatedAt)
            .Take(4)
            .Select(e => new RecentActivityItem
            {
                OccurredAt = e.CreatedAt,
                Category = "Employee",
                Description = $"Employee profile created: {e.FullName} ({e.EmployeeNumber})"
            }));

        return items
            .OrderByDescending(i => i.OccurredAt)
            .Take(12)
            .ToList();
    }
}
