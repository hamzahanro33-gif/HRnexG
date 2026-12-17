using HRManagementSystem.Domain.Entities;

namespace HRManagementSystem.Repository.Repositories;

public interface IPayrollRepository : IRepository<PayrollRecord>
{
    Task<PayrollRecord?> GetByEmployeeAndPeriodAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default);

    Task<PayrollRecord?> GetByTimecardIdAsync(int timecardId, CancellationToken cancellationToken = default);

    Task<PayrollRecord?> GetWithDetailsAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PayrollRecord>> GetByEmployeeIdAsync(
        int employeeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PayrollRecord>> GetByPeriodAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);
}
