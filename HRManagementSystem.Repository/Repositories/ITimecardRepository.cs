using HRManagementSystem.Domain.Entities;

namespace HRManagementSystem.Repository.Repositories;

public interface ITimecardRepository : IRepository<Timecard>
{
    Task<Timecard?> GetByEmployeeAndPeriodAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default);

    Task<Timecard?> GetWithDetailsAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Timecard>> GetByPeriodWithDetailsAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);
}
