using HRManagementSystem.Domain.Entities;

namespace HRManagementSystem.Service.Interfaces;

public interface IAttendanceService
{
    Task<AttendanceRecord?> GetOpenSessionAsync(int employeeId, CancellationToken cancellationToken = default);
    Task<AttendanceRecord?> GetTodayRecordAsync(int employeeId, CancellationToken cancellationToken = default);
    Task<AttendanceRecord> ClockInAsync(int employeeId, DateTimeOffset? clockInAt = null, CancellationToken cancellationToken = default);
    Task<AttendanceRecord> ClockOutAsync(int employeeId, DateTimeOffset? clockOutAt = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AttendanceRecord>> GetMonthlyRecordsAsync(int employeeId, int year, int month, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AttendanceRecord>> GetMonthlyRecordsForHrAsync(int year, int month, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AttendanceRecord>> GetMonthlyRecordsForDepartmentAsync(int departmentId, int year, int month, CancellationToken cancellationToken = default);
    Task<EmployeeAttendanceSummary> GetEmployeeSummaryAsync(int employeeId, int year, int month, CancellationToken cancellationToken = default);
}

public class EmployeeAttendanceSummary
{
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal TotalActualHours { get; set; }
    public int TotalLateMinutes { get; set; }
    public decimal TotalOvertimeHours { get; set; }
    public int CompletedDays { get; set; }
    public int OpenSessions { get; set; }
    public bool HasDraftTimecard { get; set; }
    public bool HasFinalizedTimecard { get; set; }
}
