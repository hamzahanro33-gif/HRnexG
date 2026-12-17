using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Domain.Enums;
using HRManagementSystem.Repository.Repositories;
using HRManagementSystem.Service.Interfaces;

namespace HRManagementSystem.Service.Services;

public class TimecardService : Interfaces.ITimecardService
{
    private readonly IUnitOfWork _unitOfWork;

    public TimecardService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public Task<Timecard?> GetByEmployeeAndPeriodAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
        => _unitOfWork.Timecards.GetByEmployeeAndPeriodAsync(employeeId, year, month, cancellationToken);

    public Task<Timecard> GenerateMonthlyTimecardAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
        => SyncDraftTimecardAsync(employeeId, year, month, cancellationToken);

    public async Task<Timecard> SyncDraftTimecardAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var existing = await _unitOfWork.Timecards.GetByEmployeeAndPeriodAsync(employeeId, year, month, cancellationToken);
        if (existing?.Status == TimecardStatus.Finalized)
        {
            return existing;
        }

        var attendanceRecords = await _unitOfWork.AttendanceRecords.GetTrackedByEmployeeAndMonthAsync(
            employeeId,
            year,
            month,
            cancellationToken);

        var completedRecords = attendanceRecords
            .Where(r => r.ClockOutAt.HasValue || r.Status == AttendanceStatus.Absent)
            .ToList();

        var timecard = existing ?? new Timecard
        {
            EmployeeId = employeeId,
            Year = year,
            Month = month,
            Status = TimecardStatus.Draft,
            GeneratedAt = DateTime.UtcNow
        };

        timecard.TotalActualHours = completedRecords.Sum(a => a.ActualHoursWorked);
        timecard.TotalLateMinutes = completedRecords.Sum(a => a.LateMinutes);
        timecard.UnexcusedAbsences = completedRecords.Count(a => a.Status == AttendanceStatus.Absent);
        var calculatedOvertime = completedRecords.Sum(a => a.OvertimeHours);
        timecard.ApprovedOvertimeHours = existing is null
            ? 0m
            : Math.Min(timecard.ApprovedOvertimeHours, calculatedOvertime);
        timecard.UpdatedAt = DateTime.UtcNow;

        if (existing is null)
        {
            await _unitOfWork.Timecards.AddAsync(timecard, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        else
        {
            _unitOfWork.Timecards.Update(timecard);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        foreach (var record in completedRecords.Where(r => r.TimecardId != timecard.Id))
        {
            record.TimecardId = timecard.Id;
            record.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.AttendanceRecords.Update(record);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return timecard;
    }

    public async Task<Timecard> FinalizeTimecardAsync(int timecardId, CancellationToken cancellationToken = default)
    {
        var timecard = await _unitOfWork.Timecards.GetWithDetailsAsync(timecardId, cancellationToken)
            ?? throw new InvalidOperationException("Timecard not found.");

        if (timecard.Status == TimecardStatus.Finalized)
        {
            return timecard;
        }

        timecard.Status = TimecardStatus.Finalized;
        timecard.FinalizedAt = DateTime.UtcNow;
        timecard.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Timecards.Update(timecard);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return timecard;
    }

    public async Task<Timecard> ApproveOvertimeAsync(
        int timecardId,
        decimal approvedHours,
        CancellationToken cancellationToken = default)
    {
        var timecard = await _unitOfWork.Timecards.GetByIdAsync(timecardId, cancellationToken)
            ?? throw new InvalidOperationException("Timecard not found.");
        if (timecard.Status != TimecardStatus.Draft)
            throw new InvalidOperationException("Overtime can only be approved on a draft timecard.");
        if (approvedHours < 0m)
            throw new InvalidOperationException("Approved overtime cannot be negative.");

        var records = await _unitOfWork.AttendanceRecords.GetTrackedByEmployeeAndMonthAsync(
            timecard.EmployeeId, timecard.Year, timecard.Month, cancellationToken);
        var availableOvertime = records
            .Where(r => r.ClockOutAt.HasValue || r.Status == AttendanceStatus.Absent)
            .Sum(r => r.OvertimeHours);
        if (approvedHours > availableOvertime)
            throw new InvalidOperationException($"Approved overtime cannot exceed the recorded {availableOvertime:0.00} hours.");

        timecard.ApprovedOvertimeHours = Math.Round(approvedHours, 2);
        timecard.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.Timecards.Update(timecard);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return timecard;
    }

    public async Task<BulkPayrollResult> SyncTimecardsForPeriodAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var attendanceRecords = await _unitOfWork.AttendanceRecords.GetByMonthWithEmployeesAsync(year, month, cancellationToken);
        var employeeIds = attendanceRecords
            .Where(r => r.ClockOutAt.HasValue || r.Status == AttendanceStatus.Absent)
            .Select(r => r.EmployeeId)
            .Distinct()
            .ToList();

        var synced = 0;
        var skipped = 0;
        var messages = new List<string>();

        foreach (var employeeId in employeeIds)
        {
            var existing = await _unitOfWork.Timecards.GetByEmployeeAndPeriodAsync(employeeId, year, month, cancellationToken);
            if (existing?.Status == TimecardStatus.Finalized)
            {
                skipped++;
                continue;
            }

            await SyncDraftTimecardAsync(employeeId, year, month, cancellationToken);
            synced++;
        }

        if (employeeIds.Count == 0)
        {
            messages.Add("No completed attendance records found for this period.");
        }
        else
        {
            messages.Add($"Synced {synced} draft timecard(s). Skipped {skipped} already finalized.");
        }

        return new BulkPayrollResult
        {
            ProcessedCount = synced,
            SkippedCount = skipped,
            Messages = messages
        };
    }

    public async Task<BulkPayrollResult> FinalizeDraftTimecardsForPeriodAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default)
    {
        var timecards = await _unitOfWork.Timecards.GetByPeriodWithDetailsAsync(year, month, cancellationToken);
        var draftTimecards = timecards.Where(t => t.Status == TimecardStatus.Draft).ToList();

        var finalized = 0;
        foreach (var timecard in draftTimecards)
        {
            await FinalizeTimecardAsync(timecard.Id, cancellationToken);
            finalized++;
        }

        return new BulkPayrollResult
        {
            ProcessedCount = finalized,
            SkippedCount = timecards.Count - draftTimecards.Count,
            Messages =
            [
                draftTimecards.Count == 0
                    ? "No draft timecards to finalize for this period."
                    : $"Finalized {finalized} timecard(s). Attendance for those employees is now locked for this month."
            ]
        };
    }
}
