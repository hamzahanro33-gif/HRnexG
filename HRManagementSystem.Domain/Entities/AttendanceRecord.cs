using HRManagementSystem.Domain.Common;
using HRManagementSystem.Domain.Enums;

namespace HRManagementSystem.Domain.Entities;

public class AttendanceRecord : BaseEntity
{
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public DateOnly WorkDate { get; set; }
    public DateTimeOffset? ClockInAt { get; set; }
    public DateTimeOffset? ClockOutAt { get; set; }

    public decimal ActualHoursWorked { get; set; }
    public int LateMinutes { get; set; }
    public decimal OvertimeHours { get; set; }
    public AttendanceStatus Status { get; set; } = AttendanceStatus.Present;
    public string? Notes { get; set; }

    public int? TimecardId { get; set; }
    public Timecard? Timecard { get; set; }
}
