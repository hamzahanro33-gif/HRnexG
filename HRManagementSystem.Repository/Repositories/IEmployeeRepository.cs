using HRManagementSystem.Domain.Entities;

namespace HRManagementSystem.Repository.Repositories;

public interface IEmployeeRepository : IRepository<Employee>
{
    Task<Employee?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<Employee?> GetWithDepartmentAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Employee>> GetByDepartmentIdAsync(int departmentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Employee>> GetAllWithDepartmentAsync(CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmployeeNumberAsync(string employeeNumber, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, int? excludeId = null, CancellationToken cancellationToken = default);
    Task<string> GetNextEmployeeNumberAsync(CancellationToken cancellationToken = default);
}
