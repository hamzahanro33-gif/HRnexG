using HRManagementSystem.Domain.Entities;

namespace HRManagementSystem.Service.Interfaces;

public interface ITimecardService
{
    Task<Timecard?> GetByEmployeeAndPeriodAsync(int employeeId, int year, int month, CancellationToken cancellationToken = default);
    Task<Timecard> GenerateMonthlyTimecardAsync(int employeeId, int year, int month, CancellationToken cancellationToken = default);
    Task<Timecard> SyncDraftTimecardAsync(int employeeId, int year, int month, CancellationToken cancellationToken = default);
    Task<Timecard> ApproveOvertimeAsync(int timecardId, decimal approvedHours, CancellationToken cancellationToken = default);
    Task<Timecard> FinalizeTimecardAsync(int timecardId, CancellationToken cancellationToken = default);
    Task<BulkPayrollResult> SyncTimecardsForPeriodAsync(int year, int month, CancellationToken cancellationToken = default);
    Task<BulkPayrollResult> FinalizeDraftTimecardsForPeriodAsync(int year, int month, CancellationToken cancellationToken = default);
}
