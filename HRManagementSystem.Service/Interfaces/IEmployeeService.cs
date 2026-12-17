using HRManagementSystem.Domain.Entities;

namespace HRManagementSystem.Service.Interfaces;

public interface IEmployeeService
{
    Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Employee?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Employee>> GetByDepartmentIdAsync(int departmentId, CancellationToken cancellationToken = default);
    Task<string> GenerateEmployeeNumberAsync(CancellationToken cancellationToken = default);

    Task<Employee> CreateAsync(
        string userId,
        string? employeeNumber,
        string firstName,
        string lastName,
        string email,
        string? phoneNumber,
        DateOnly hireDate,
        int departmentId,
        decimal baseSalary,
        decimal annualLeaveBalance,
        decimal sickLeaveBalance,
        bool isActive = true,
        CancellationToken cancellationToken = default);

    Task UpdateAsync(
        int id,
        string firstName,
        string lastName,
        string? phoneNumber,
        int departmentId,
        decimal baseSalary,
        decimal annualLeaveBalance,
        decimal sickLeaveBalance,
        bool isActive,
        CancellationToken cancellationToken = default);

    Task SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default);

}
