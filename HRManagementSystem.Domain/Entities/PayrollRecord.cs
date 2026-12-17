using HRManagementSystem.Domain.Common;
using HRManagementSystem.Domain.Enums;

namespace HRManagementSystem.Domain.Entities;

public class PayrollRecord : BaseEntity
{
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public int TimecardId { get; set; }
    public Timecard Timecard { get; set; } = null!;

    public int Year { get; set; }
    public int Month { get; set; }

    public decimal BaseSalarySnapshot { get; set; }
    public decimal GrossSalary { get; set; }
    public decimal LateDeduction { get; set; }
    public decimal AbsenceDeduction { get; set; }
    public decimal OvertimePay { get; set; }
    public decimal OtherDeductions { get; set; }
    public decimal OtherAdditions { get; set; }
    public decimal NetSalary { get; set; }

    public PayrollStatus Status { get; set; } = PayrollStatus.Draft;
    public DateTime? ProcessedAt { get; set; }
    public string? Notes { get; set; }
}
