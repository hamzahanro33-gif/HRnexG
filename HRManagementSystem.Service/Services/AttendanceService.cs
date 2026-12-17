using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Domain.Enums;
using HRManagementSystem.Domain.Settings;
using HRManagementSystem.Repository.Repositories;
using HRManagementSystem.Service.Attendance;
using HRManagementSystem.Service.Interfaces;
using Microsoft.Extensions.Options;

namespace HRManagementSystem.Service.Services;

public class AttendanceService : Interfaces.IAttendanceService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITimecardService _timecardService;
    private readonly AttendanceSettings _settings;

    public AttendanceService(
        IUnitOfWork unitOfWork,
        ITimecardService timecardService,
        IOptions<AttendanceSettings> settings)
    {
        _unitOfWork = unitOfWork;
        _timecardService = timecardService;
        _settings = settings.Value;
    }

    public Task<AttendanceRecord?> GetOpenSessionAsync(int employeeId, CancellationToken cancellationToken = default)
        => _unitOfWork.AttendanceRecords.GetOpenSessionAsync(employeeId, cancellationToken);

    public async Task<AttendanceRecord?> GetTodayRecordAsync(int employeeId, CancellationToken cancellationToken = default)
    {
        var workDate = AttendanceCalculator.GetWorkDate(DateTimeOffset.UtcNow, _settings);
        return await _unitOfWork.AttendanceRecords.GetByWorkDateAsync(employeeId, workDate, cancellationToken);
    }

    public async Task<AttendanceRecord> ClockInAsync(
        int employeeId,
        DateTimeOffset? clockInAt = null,
        CancellationToken cancellationToken = default)
    {
        var employee = await _unitOfWork.Employees.GetByIdAsync(employeeId, cancellationToken)
            ?? throw new InvalidOperationException("Employee not found.");

        if (!employee.IsActive)
        {
            throw new InvalidOperationException("Inactive employees cannot clock in.");
        }

        var timestamp = clockInAt ?? DateTimeOffset.UtcNow;
        var workDate = AttendanceCalculator.GetWorkDate(timestamp, _settings);

        var openSession = await _unitOfWork.AttendanceRecords.GetOpenSessionAsync(employeeId, cancellationToken);
        if (openSession is not null)
        {
            throw new InvalidOperationException("You already have an open clock-in session. Please clock out first.");
        }

        var existingDayRecord = await _unitOfWork.AttendanceRecords.GetByWorkDateAsync(employeeId, workDate, cancellationToken);
        if (existingDayRecord is not null)
        {
            throw new InvalidOperationException("You have already clocked in for today.");
        }

        var record = new AttendanceRecord
        {
            EmployeeId = employeeId,
            WorkDate = workDate,
            ClockInAt = timestamp,
            LateMinutes = AttendanceCalculator.CalculateLateMinutes(timestamp, workDate, _settings),
            Status = AttendanceStatus.Present
        };

        await _unitOfWork.AttendanceRecords.AddAsync(record, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return record;
    }

    public async Task<AttendanceRecord> ClockOutAsync(
        int employeeId,
        DateTimeOffset? clockOutAt = null,
        CancellationToken cancellationToken = default)
    {
        var employee = await _unitOfWork.Employees.GetByIdAsync(employeeId, cancellationToken)
            ?? throw new InvalidOperationException("Employee not found.");

        if (!employee.IsActive)
        {
            throw new InvalidOperationException("Inactive employees cannot clock out.");
        }

        var openSession = await _unitOfWork.AttendanceRecords.GetOpenSessionAsync(employeeId, cancellationToken)
            ?? throw new InvalidOperationException("No open attendance session found.");

        if (openSession.TimecardId.HasValue)
        {
            var linkedTimecard = await _unitOfWork.Timecards.GetByIdAsync(openSession.TimecardId.Value, cancellationToken);
            if (linkedTimecard?.Status == TimecardStatus.Finalized)
            {
                throw new InvalidOperationException("This attendance record is locked by a finalized timecard.");
            }
        }

        var timestamp = clockOutAt ?? DateTimeOffset.UtcNow;
        if (timestamp <= openSession.ClockInAt!.Value)
        {
            throw new InvalidOperationException("Clock-out time must be later than the recorded clock-in time.");
        }

        openSession.ClockOutAt = timestamp;
        openSession.ActualHoursWorked = AttendanceCalculator.CalculateActualHoursWorked(openSession.ClockInAt.Value, timestamp);
        openSession.OvertimeHours = AttendanceCalculator.CalculateOvertimeHours(openSession.ActualHoursWorked, _settings);
        openSession.Status = openSession.ActualHoursWorked >= _settings.StandardDailyHours / 2m
            ? AttendanceStatus.Present
            : AttendanceStatus.Partial;
        openSession.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.AttendanceRecords.Update(openSession);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _timecardService.SyncDraftTimecardAsync(employeeId, openSession.WorkDate.Year, openSession.WorkDate.Month, cancellationToken);

        return openSession;
    }

    public Task<IReadOnlyList<AttendanceRecord>> GetMonthlyRecordsAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
        => _unitOfWork.AttendanceRecords.GetByEmployeeAndMonthAsync(employeeId, year, month, cancellationToken);

    public Task<IReadOnlyList<AttendanceRecord>> GetMonthlyRecordsForHrAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
        => _unitOfWork.AttendanceRecords.GetByMonthWithEmployeesAsync(year, month, cancellationToken);

    public Task<IReadOnlyList<AttendanceRecord>> GetMonthlyRecordsForDepartmentAsync(
        int departmentId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
        => _unitOfWork.AttendanceRecords.GetByMonthForDepartmentAsync(departmentId, year, month, cancellationToken);

    public async Task<Interfaces.EmployeeAttendanceSummary> GetEmployeeSummaryAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var records = await _unitOfWork.AttendanceRecords.GetByEmployeeAndMonthAsync(employeeId, year, month, cancellationToken);
        var timecard = await _unitOfWork.Timecards.GetByEmployeeAndPeriodAsync(employeeId, year, month, cancellationToken);

        var completed = records.Where(r => r.ClockOutAt.HasValue || r.Status == AttendanceStatus.Absent).ToList();

        return new Interfaces.EmployeeAttendanceSummary
        {
            Year = year,
            Month = month,
            TotalActualHours = completed.Sum(r => r.ActualHoursWorked),
            TotalLateMinutes = completed.Sum(r => r.LateMinutes),
            TotalOvertimeHours = completed.Sum(r => r.OvertimeHours),
            CompletedDays = completed.Count(r => r.ClockOutAt.HasValue),
            OpenSessions = records.Count(r => r.ClockInAt.HasValue && !r.ClockOutAt.HasValue),
            HasDraftTimecard = timecard?.Status == TimecardStatus.Draft,
            HasFinalizedTimecard = timecard?.Status == TimecardStatus.Finalized
        };
    }
}
