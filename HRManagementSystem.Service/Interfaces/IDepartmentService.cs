using HRManagementSystem.Domain.Entities;

namespace HRManagementSystem.Service.Interfaces;

public interface IDepartmentService
{
    Task<Department?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Department>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<string> GenerateDepartmentCodeAsync(CancellationToken cancellationToken = default);

    Task<Department> CreateAsync(
        string name,
        string? code,
        string? description,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        int id,
        string name,
        string? description,
        bool isActive,
        CancellationToken cancellationToken = default);

    Task AssignManagerAsync(
        int departmentId,
        int? managerEmployeeId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
