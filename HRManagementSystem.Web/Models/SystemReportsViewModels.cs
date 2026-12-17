namespace HRManagementSystem.Web.Models;

public class SystemReportsViewModel
{
    public int SelectedYear { get; set; }
    public int SelectedMonth { get; set; }
    public string PeriodDisplay { get; set; } = string.Empty;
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
    public int LeavePendingManager { get; set; }
    public int LeavePendingHr { get; set; }
    public int LeaveApproved { get; set; }
    public int LeaveRejected { get; set; }
    public int LeaveTotal { get; set; }
    public decimal LeaveApprovedDaysThisMonth { get; set; }
    public decimal AttendanceTotalHours { get; set; }
    public int AttendanceLateMinutes { get; set; }
    public decimal AttendanceOvertimeHours { get; set; }
    public int AttendanceCompletedDays { get; set; }
    public int AttendanceEmployeesWithRecords { get; set; }
    public int PayrollDraftTimecards { get; set; }
    public int PayrollReadyToProcess { get; set; }
    public int PayrollProcessed { get; set; }
    public decimal PayrollTotalNet { get; set; }
    public IReadOnlyList<DepartmentReportRowViewModel> Departments { get; set; } = [];
    public IReadOnlyList<RecentActivityRowViewModel> RecentActivity { get; set; } = [];
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}

public class DepartmentReportRowViewModel
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ManagerName { get; set; } = string.Empty;
    public int EmployeeCount { get; set; }
    public int ActiveEmployeeCount { get; set; }
    public bool IsActive { get; set; }
}

public class RecentActivityRowViewModel
{
    public DateTime OccurredAt { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
