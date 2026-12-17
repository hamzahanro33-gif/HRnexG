namespace HRManagementSystem.Web.Models;

public class AttendanceRecordViewModel
{
    public DateOnly WorkDate { get; set; }
    public DateTimeOffset? ClockInAt { get; set; }
    public DateTimeOffset? ClockOutAt { get; set; }
    public decimal ActualHoursWorked { get; set; }
    public int LateMinutes { get; set; }
    public decimal OvertimeHours { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsLinkedToTimecard { get; set; }
}

public class EmployeeAttendanceViewModel
{
    public string EmployeeName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string CompanyTimeZoneId { get; set; } = string.Empty;
    public string LocalTimeDisplay { get; set; } = string.Empty;
    public string WorkDayStartTime { get; set; } = string.Empty;
    public int LateGracePeriodMinutes { get; set; }
    public decimal StandardDailyHours { get; set; }

    public bool CanClockIn { get; set; }
    public bool CanClockOut { get; set; }
    public bool HasCompletedToday { get; set; }

    public AttendanceRecordViewModel? TodayRecord { get; set; }
    public AttendanceSummaryViewModel MonthlySummary { get; set; } = new();
    public IReadOnlyList<AttendanceRecordViewModel> MonthlyRecords { get; set; } = [];

    public int SelectedYear { get; set; }
    public int SelectedMonth { get; set; }
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}

public class AttendanceSummaryViewModel
{
    public decimal TotalActualHours { get; set; }
    public int TotalLateMinutes { get; set; }
    public decimal TotalOvertimeHours { get; set; }
    public int CompletedDays { get; set; }
    public bool HasDraftTimecard { get; set; }
    public bool HasFinalizedTimecard { get; set; }
}

public class HrAttendanceRowViewModel
{
    public string EmployeeNumber { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public DateOnly WorkDate { get; set; }
    public DateTimeOffset? ClockInAt { get; set; }
    public DateTimeOffset? ClockOutAt { get; set; }
    public decimal ActualHoursWorked { get; set; }
    public int LateMinutes { get; set; }
    public decimal OvertimeHours { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class ManagerAttendanceEmployeeSummaryViewModel
{
    public string EmployeeNumber { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public int CompletedDays { get; set; }
    public decimal TotalActualHours { get; set; }
    public int TotalLateMinutes { get; set; }
    public decimal TotalOvertimeHours { get; set; }
}

public class ManagerAttendanceViewModel
{
    public string DepartmentName { get; set; } = string.Empty;
    public int SelectedYear { get; set; }
    public int SelectedMonth { get; set; }
    public string PeriodDisplay { get; set; } = string.Empty;
    public string CompanyTimeZoneId { get; set; } = string.Empty;
    public AttendanceSummaryViewModel DepartmentSummary { get; set; } = new();
    public IReadOnlyList<ManagerAttendanceEmployeeSummaryViewModel> EmployeeSummaries { get; set; } = [];
    public IReadOnlyList<HrAttendanceRowViewModel> Records { get; set; } = [];
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}

public class HrAttendanceViewModel
{
    public int SelectedYear { get; set; }
    public int SelectedMonth { get; set; }
    public string CompanyTimeZoneId { get; set; } = string.Empty;
    public AttendanceSummaryViewModel OrganizationSummary { get; set; } = new();
    public IReadOnlyList<HrAttendanceRowViewModel> Records { get; set; } = [];
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}
