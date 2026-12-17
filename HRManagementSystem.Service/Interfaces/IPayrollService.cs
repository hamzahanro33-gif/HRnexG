using HRManagementSystem.Domain.Entities;

namespace HRManagementSystem.Service.Interfaces;

public interface IPayrollService
{
    Task<PayrollRecord?> GetByEmployeeAndPeriodAsync(int employeeId, int year, int month, CancellationToken cancellationToken = default);
    Task<PayrollRecord?> GetWithDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PayrollRecord>> GetPayslipsForEmployeeAsync(int employeeId, CancellationToken cancellationToken = default);
    Task<HrPayrollPeriodOverview> GetHrPeriodOverviewAsync(int year, int month, CancellationToken cancellationToken = default);
    Task<PayrollRecord> ProcessPayrollFromTimecardAsync(int timecardId, CancellationToken cancellationToken = default);
    Task<BulkPayrollResult> ProcessPayrollForPeriodAsync(int year, int month, CancellationToken cancellationToken = default);
}
