namespace HRManagementSystem.Service.Interfaces;

public class HrPayrollPeriodOverview
{
    public int Year { get; set; }
    public int Month { get; set; }
    public IReadOnlyList<HrPayrollEmployeeRow> Rows { get; set; } = [];
    public int ActiveEmployees { get; set; }
    public int EmployeesWithAttendance { get; set; }
    public int DraftTimecards { get; set; }
    public int FinalizedWithoutPayroll { get; set; }
    public int ProcessedPayrolls { get; set; }
    public decimal TotalNetPayroll { get; set; }
}

public class HrPayrollEmployeeRow
{
    public int EmployeeId { get; set; }
    public string EmployeeNumber { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public decimal BaseSalary { get; set; }
    public int CompletedAttendanceDays { get; set; }
    public int? TimecardId { get; set; }
    public string TimecardStatus { get; set; } = "None";
    public decimal TotalActualHours { get; set; }
    public decimal TotalOvertimeHours { get; set; }
    public int TotalLateMinutes { get; set; }
    public int UnexcusedAbsences { get; set; }
    public decimal ApprovedOvertimeHours { get; set; }
    public int? PayrollId { get; set; }
    public string PayrollStatus { get; set; } = "None";
    public decimal? NetSalary { get; set; }
}

public class BulkPayrollResult
{
    public int ProcessedCount { get; set; }
    public int SkippedCount { get; set; }
    public IReadOnlyList<string> Messages { get; set; } = [];
}
