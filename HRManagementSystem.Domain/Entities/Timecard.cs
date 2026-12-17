using HRManagementSystem.Domain.Common;
using HRManagementSystem.Domain.Enums;

namespace HRManagementSystem.Domain.Entities;

public class Timecard : BaseEntity
{
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public int Year { get; set; }
    public int Month { get; set; }

    public decimal TotalActualHours { get; set; }
    public int TotalLateMinutes { get; set; }
    public int UnexcusedAbsences { get; set; }
    public decimal ApprovedOvertimeHours { get; set; }

    public TimecardStatus Status { get; set; } = TimecardStatus.Draft;
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public DateTime? FinalizedAt { get; set; }

    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = [];
    public PayrollRecord? PayrollRecord { get; set; }
}
