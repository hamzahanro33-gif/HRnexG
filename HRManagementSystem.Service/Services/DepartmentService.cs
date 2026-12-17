using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Repository.Repositories;

namespace HRManagementSystem.Service.Services;

public class DepartmentService : Interfaces.IDepartmentService
{
    private readonly IUnitOfWork _unitOfWork;

    public DepartmentService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public Task<Department?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => _unitOfWork.Departments.GetWithEmployeesAsync(id, cancellationToken);

    public Task<IReadOnlyList<Department>> GetAllAsync(CancellationToken cancellationToken = default)
        => _unitOfWork.Departments.GetAllWithManagerAsync(cancellationToken);

    public Task<string> GenerateDepartmentCodeAsync(CancellationToken cancellationToken = default)
        => _unitOfWork.Departments.GetNextDepartmentCodeAsync(cancellationToken);

    public async Task<Department> CreateAsync(
        string name,
        string? code,
        string? description,
        CancellationToken cancellationToken = default)
    {
        name = name.Trim();
        code = string.IsNullOrWhiteSpace(code)
            ? await GenerateDepartmentCodeAsync(cancellationToken)
            : code.Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("Department name is required.");
        }

        if (await _unitOfWork.Departments.ExistsByCodeAsync(code, cancellationToken: cancellationToken))
        {
            throw new InvalidOperationException($"Department code '{code}' is already in use.");
        }

        var department = new Department
        {
            Name = name,
            Code = code,
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            IsActive = true
        };

        await _unitOfWork.Departments.AddAsync(department, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return (await _unitOfWork.Departments.GetWithEmployeesAsync(department.Id, cancellationToken))!;
    }

    public async Task UpdateAsync(
        int id,
        string name,
        string? description,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var department = await _unitOfWork.Departments.GetWithEmployeesAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("Department not found.");

        name = name.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("Department name is required.");
        }

        if (!isActive && department.Employees.Any(e => e.IsActive))
        {
            throw new InvalidOperationException("Move or deactivate employees before deactivating this department.");
        }

        department.Name = name;
        department.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        department.IsActive = isActive;
        department.UpdatedAt = DateTime.UtcNow;

        if (!isActive)
        {
            department.ManagerId = null;
        }

        _unitOfWork.Departments.Update(department);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task AssignManagerAsync(
        int departmentId,
        int? managerEmployeeId,
        CancellationToken cancellationToken = default)
    {
        var department = await _unitOfWork.Departments.GetByIdAsync(departmentId, cancellationToken)
            ?? throw new InvalidOperationException("Department not found.");

        if (!department.IsActive)
        {
            throw new InvalidOperationException("Cannot assign a manager to an inactive department.");
        }

        if (managerEmployeeId is null)
        {
            department.ManagerId = null;
            department.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.Departments.Update(department);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return;
        }

        var manager = await _unitOfWork.Employees.GetByIdAsync(managerEmployeeId.Value, cancellationToken)
            ?? throw new InvalidOperationException("Selected manager was not found.");

        if (!manager.IsActive)
        {
            throw new InvalidOperationException("Inactive employees cannot be assigned as department managers.");
        }

        if (manager.DepartmentId != departmentId)
        {
            var previousManagedDepartment = await _unitOfWork.Departments.FirstOrDefaultAsync(
                d => d.ManagerId == manager.Id,
                cancellationToken);

            if (previousManagedDepartment is not null)
            {
                previousManagedDepartment.ManagerId = null;
                previousManagedDepartment.UpdatedAt = DateTime.UtcNow;
                _unitOfWork.Departments.Update(previousManagedDepartment);
            }

            manager.DepartmentId = departmentId;
            manager.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.Employees.Update(manager);
        }

        department.ManagerId = manager.Id;
        department.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Departments.Update(department);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var department = await _unitOfWork.Departments.GetWithEmployeesAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("Department not found.");

        if (department.Code is "HR" or "IT")
        {
            throw new InvalidOperationException("Built-in departments HR and IT cannot be deleted.");
        }

        if (department.Employees.Count > 0)
        {
            throw new InvalidOperationException(
                "Move or delete all employees in this department before deleting it.");
        }

        department.ManagerId = null;
        _unitOfWork.Departments.Remove(department);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
