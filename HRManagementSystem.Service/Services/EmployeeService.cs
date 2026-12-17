using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Repository.Repositories;

namespace HRManagementSystem.Service.Services;

public class EmployeeService : Interfaces.IEmployeeService
{
    private readonly IUnitOfWork _unitOfWork;

    public EmployeeService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public Task<Employee?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => _unitOfWork.Employees.GetWithDepartmentAsync(id, cancellationToken);

    public Task<Employee?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
        => _unitOfWork.Employees.GetByUserIdAsync(userId, cancellationToken);

    public Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken = default)
        => _unitOfWork.Employees.GetAllWithDepartmentAsync(cancellationToken);

    public Task<IReadOnlyList<Employee>> GetByDepartmentIdAsync(int departmentId, CancellationToken cancellationToken = default)
        => _unitOfWork.Employees.GetByDepartmentIdAsync(departmentId, cancellationToken);

    public Task<string> GenerateEmployeeNumberAsync(CancellationToken cancellationToken = default)
        => _unitOfWork.Employees.GetNextEmployeeNumberAsync(cancellationToken);

    public async Task<Employee> CreateAsync(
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
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new InvalidOperationException("A user account is required for every employee.");
        }

        employeeNumber = string.IsNullOrWhiteSpace(employeeNumber)
            ? await GenerateEmployeeNumberAsync(cancellationToken)
            : employeeNumber.Trim();
        firstName = firstName.Trim();
        lastName = lastName.Trim();
        email = email.Trim();

        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
        {
            throw new InvalidOperationException("First and last name are required.");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new InvalidOperationException("Email is required.");
        }

        if (baseSalary < 0)
        {
            throw new InvalidOperationException("Base salary cannot be negative.");
        }

        if (annualLeaveBalance < 0 || sickLeaveBalance < 0)
        {
            throw new InvalidOperationException("Leave balances cannot be negative.");
        }

        var department = await _unitOfWork.Departments.GetByIdAsync(departmentId, cancellationToken)
            ?? throw new InvalidOperationException("Selected department was not found.");

        if (!department.IsActive && isActive)
        {
            throw new InvalidOperationException("Cannot assign an active employee to an inactive department.");
        }

        if (await _unitOfWork.Employees.ExistsByEmployeeNumberAsync(employeeNumber, cancellationToken: cancellationToken))
        {
            throw new InvalidOperationException($"Employee number '{employeeNumber}' is already in use.");
        }

        if (await _unitOfWork.Employees.ExistsByEmailAsync(email, cancellationToken: cancellationToken))
        {
            throw new InvalidOperationException($"Email '{email}' is already assigned to another employee.");
        }

        if (await _unitOfWork.Employees.GetByUserIdAsync(userId, cancellationToken) is not null)
        {
            throw new InvalidOperationException("This user account is already linked to an employee profile.");
        }

        var employee = new Employee
        {
            UserId = userId,
            EmployeeNumber = employeeNumber,
            FirstName = firstName,
            LastName = lastName,
            Email = email,
            PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim(),
            HireDate = hireDate,
            IsActive = isActive,
            BaseSalary = baseSalary,
            AnnualLeaveBalance = annualLeaveBalance,
            SickLeaveBalance = sickLeaveBalance,
            DepartmentId = departmentId
        };

        await _unitOfWork.Employees.AddAsync(employee, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return (await _unitOfWork.Employees.GetWithDepartmentAsync(employee.Id, cancellationToken))!;
    }

    public async Task UpdateAsync(
        int id,
        string firstName,
        string lastName,
        string? phoneNumber,
        int departmentId,
        decimal baseSalary,
        decimal annualLeaveBalance,
        decimal sickLeaveBalance,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var employee = await _unitOfWork.Employees.GetByIdAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("Employee not found.");

        firstName = firstName.Trim();
        lastName = lastName.Trim();

        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
        {
            throw new InvalidOperationException("First and last name are required.");
        }

        if (baseSalary < 0)
        {
            throw new InvalidOperationException("Base salary cannot be negative.");
        }

        if (annualLeaveBalance < 0 || sickLeaveBalance < 0)
        {
            throw new InvalidOperationException("Leave balances cannot be negative.");
        }

        var department = await _unitOfWork.Departments.GetByIdAsync(departmentId, cancellationToken)
            ?? throw new InvalidOperationException("Selected department was not found.");

        if (!department.IsActive && isActive)
        {
            throw new InvalidOperationException("Cannot assign an active employee to an inactive department.");
        }

        if (!isActive && department.ManagerId == employee.Id)
        {
            throw new InvalidOperationException("Remove this employee as department manager before deactivating them.");
        }

        employee.FirstName = firstName;
        employee.LastName = lastName;
        employee.PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
        employee.DepartmentId = departmentId;
        employee.BaseSalary = baseSalary;
        employee.AnnualLeaveBalance = annualLeaveBalance;
        employee.SickLeaveBalance = sickLeaveBalance;
        employee.IsActive = isActive;
        employee.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Employees.Update(employee);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        var employee = await _unitOfWork.Employees.GetWithDepartmentAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("Employee not found.");

        if (!isActive)
        {
            var managedDepartment = await _unitOfWork.Departments.FirstOrDefaultAsync(
                d => d.ManagerId == employee.Id,
                cancellationToken);

            if (managedDepartment is not null)
            {
                throw new InvalidOperationException(
                    $"Remove {employee.FullName} as manager of {managedDepartment.Name} before deactivating them.");
            }
        }
        else if (employee.Department is not null && !employee.Department.IsActive)
        {
            throw new InvalidOperationException("Cannot activate an employee assigned to an inactive department.");
        }

        employee.IsActive = isActive;
        employee.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Employees.Update(employee);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

}
