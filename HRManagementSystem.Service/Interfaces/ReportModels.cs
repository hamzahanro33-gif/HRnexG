namespace HRManagementSystem.Service.Interfaces;

public class SystemReportOverview
{
    public int Year { get; set; }
    public int Month { get; set; }
    public WorkforceReportSummary Workforce { get; set; } = new();
    public LeaveReportSummary Leave { get; set; } = new();
    public AttendanceReportSummary Attendance { get; set; } = new();
    public PayrollReportSummary Payroll { get; set; } = new();
    public IReadOnlyList<DepartmentReportRow> Departments { get; set; } = [];
    public IReadOnlyList<RecentActivityItem> RecentActivity { get; set; } = [];
}

public class WorkforceReportSummary
{
    public int TotalEmployees { get; set; }
    public int ActiveEmployees { get; set; }
    public int InactiveEmployees { get; set; }
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int UsersWithoutEmployeeProfile { get; set; }
    public int AdminUsers { get; set; }
    public int HrUsers { get; set; }
    public int ManagerUsers { get; set; }
    public int EmployeeRoleUsers { get; set; }
}

public class LeaveReportSummary
{
    public int PendingManagerReview { get; set; }
    public int PendingHrApproval { get; set; }
    public int HrApproved { get; set; }
    public int Rejected { get; set; }
    public int Cancelled { get; set; }
    public int TotalRequests { get; set; }
    public decimal ApprovedDaysThisMonth { get; set; }
}

public class AttendanceReportSummary
{
    public decimal TotalActualHours { get; set; }
    public int TotalLateMinutes { get; set; }
    public decimal TotalOvertimeHours { get; set; }
    public int CompletedDays { get; set; }
    public int EmployeesWithAttendance { get; set; }
}

public class PayrollReportSummary
{
    public int DraftTimecards { get; set; }
    public int FinalizedWithoutPayroll { get; set; }
    public int ProcessedPayrolls { get; set; }
    public decimal TotalNetPayroll { get; set; }
}

public class DepartmentReportRow
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ManagerName { get; set; } = string.Empty;
    public int EmployeeCount { get; set; }
    public int ActiveEmployeeCount { get; set; }
    public bool IsActive { get; set; }
}

public class RecentActivityItem
{
    public DateTime OccurredAt { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
