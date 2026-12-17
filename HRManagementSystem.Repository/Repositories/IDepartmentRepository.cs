using HRManagementSystem.Domain.Entities;

namespace HRManagementSystem.Repository.Repositories;

public interface IDepartmentRepository : IRepository<Department>
{
    Task<Department?> GetWithEmployeesAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Department>> GetAllWithManagerAsync(CancellationToken cancellationToken = default);
    Task<bool> ExistsByCodeAsync(string code, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<string> GetNextDepartmentCodeAsync(CancellationToken cancellationToken = default);
}
