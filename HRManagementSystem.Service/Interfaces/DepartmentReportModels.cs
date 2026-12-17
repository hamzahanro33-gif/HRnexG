namespace HRManagementSystem.Service.Interfaces;

public class DepartmentReportOverview
{
    public int DepartmentId { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string ManagerName { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }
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
    public IReadOnlyList<DepartmentEmployeeReportRow> Employees { get; set; } = [];
}

public class DepartmentEmployeeReportRow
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
