namespace HRManagementSystem.Web.Models;

public class DepartmentReportViewModel
{
    public string DepartmentName { get; set; } = string.Empty;
    public string DepartmentCode { get; set; } = string.Empty;
    public string ManagerName { get; set; } = string.Empty;
    public int SelectedYear { get; set; }
    public int SelectedMonth { get; set; }
    public string PeriodDisplay { get; set; } = string.Empty;
    public int TeamSize { get; set; }
    public int ActiveTeamMembers { get; set; }
    public decimal TotalActualHours { get; set; }
    public int TotalLateMinutes { get; set; }
    public decimal TotalOvertimeHours { get; set; }
    public int CompletedAttendanceDays { get; set; }
    public int EmployeesWithAttendance { get; set; }
    public int LeavePendingManagerReview { get; set; }
    public int LeavePendingHr { get; set; }
    public int LeaveApprovedTotal { get; set; }
    public decimal LeaveApprovedDaysThisMonth { get; set; }
    public IReadOnlyList<DepartmentEmployeeReportRowViewModel> Employees { get; set; } = [];
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}

public class DepartmentEmployeeReportRowViewModel
{
    public string EmployeeNumber { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int CompletedDays { get; set; }
    public decimal TotalActualHours { get; set; }
    public int TotalLateMinutes { get; set; }
    public decimal TotalOvertimeHours { get; set; }
    public int LeaveRequestsTotal { get; set; }
    public int LeavePendingReview { get; set; }
    public decimal LeaveApprovedDaysThisMonth { get; set; }
}
