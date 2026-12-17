using System.ComponentModel.DataAnnotations;

namespace HRManagementSystem.Web.Models;

public class HrPayrollViewModel
{
    public int SelectedYear { get; set; }
    public int SelectedMonth { get; set; }
    public string PeriodDisplay { get; set; } = string.Empty;
    public int ActiveEmployees { get; set; }
    public int EmployeesWithAttendance { get; set; }
    public int DraftTimecards { get; set; }
    public int FinalizedWithoutPayroll { get; set; }
    public int ProcessedPayrolls { get; set; }
    public decimal TotalNetPayroll { get; set; }
    public IReadOnlyList<HrPayrollRowViewModel> Rows { get; set; } = [];
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}

public class HrPayrollRowViewModel
{
    public int EmployeeId { get; set; }
    public string EmployeeNumber { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public decimal BaseSalary { get; set; }
    public int CompletedAttendanceDays { get; set; }
    public int? TimecardId { get; set; }
    public string TimecardStatus { get; set; } = "None";
    public string TimecardStatusDisplay { get; set; } = "Not generated";
    public decimal TotalActualHours { get; set; }
    public decimal TotalOvertimeHours { get; set; }
    public int TotalLateMinutes { get; set; }
    public int UnexcusedAbsences { get; set; }
    public decimal ApprovedOvertimeHours { get; set; }
    public int? PayrollId { get; set; }
    public string PayrollStatus { get; set; } = "None";
    public decimal? NetSalary { get; set; }
    public bool CanSyncTimecard { get; set; }
    public bool CanFinalizeTimecard { get; set; }
    public bool CanProcessPayroll { get; set; }
}

public class EmployeePayslipsViewModel
{
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeNumber { get; set; } = string.Empty;
    public IReadOnlyList<PayslipListItemViewModel> Payslips { get; set; } = [];
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}

public class PayslipListItemViewModel
{
    public int Id { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public string PeriodDisplay { get; set; } = string.Empty;
    public decimal NetSalary { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? ProcessedAt { get; set; }
}

public class PayslipDetailsViewModel
{
    public int Id { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public string PeriodDisplay { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeNumber { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? ProcessedAt { get; set; }
    public decimal BaseSalarySnapshot { get; set; }
    public decimal GrossSalary { get; set; }
    public decimal LateDeduction { get; set; }
    public decimal AbsenceDeduction { get; set; }
    public decimal OvertimePay { get; set; }
    public decimal OtherDeductions { get; set; }
    public decimal OtherAdditions { get; set; }
    public decimal NetSalary { get; set; }
    public decimal TotalActualHours { get; set; }
    public int TotalLateMinutes { get; set; }
    public int UnexcusedAbsences { get; set; }
    public decimal ApprovedOvertimeHours { get; set; }
    public bool IsHrView { get; set; }
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}

public class PayrollPeriodFilterViewModel
{
    [Range(1, 12)]
    public int Month { get; set; }

    [Range(2000, 2100)]
    public int Year { get; set; }
}
