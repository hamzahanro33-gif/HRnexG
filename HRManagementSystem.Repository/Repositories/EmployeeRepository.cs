using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Repository.Data;
using Microsoft.EntityFrameworkCore;

namespace HRManagementSystem.Repository.Repositories;

public class EmployeeRepository : Repository<Employee>, IEmployeeRepository
{
    public EmployeeRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Employee?> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
        => await DbSet
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.UserId == userId, cancellationToken);

    public async Task<Employee?> GetWithDepartmentAsync(int id, CancellationToken cancellationToken = default)
        => await DbSet
            .Include(e => e.Department)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Employee>> GetByDepartmentIdAsync(
        int departmentId,
        CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Include(e => e.Department)
            .Where(e => e.DepartmentId == departmentId)
            .OrderBy(e => e.LastName)
            .ThenBy(e => e.FirstName)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Employee>> GetAllWithDepartmentAsync(CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Include(e => e.Department)
            .OrderBy(e => e.LastName)
            .ThenBy(e => e.FirstName)
            .ToListAsync(cancellationToken);

    public async Task<bool> ExistsByEmployeeNumberAsync(
        string employeeNumber,
        int? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var query = DbSet.Where(e => e.EmployeeNumber == employeeNumber);
        if (excludeId.HasValue)
        {
            query = query.Where(e => e.Id != excludeId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<bool> ExistsByEmailAsync(
        string email,
        int? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        var query = DbSet.Where(e => e.Email.ToLower() == normalized);
        if (excludeId.HasValue)
        {
            query = query.Where(e => e.Id != excludeId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<string> GetNextEmployeeNumberAsync(CancellationToken cancellationToken = default)
    {
        var numbers = await DbSet
            .AsNoTracking()
            .Select(e => e.EmployeeNumber)
            .ToListAsync(cancellationToken);

        var max = 0;
        foreach (var number in numbers)
        {
            if (number.Length > 4
                && number.StartsWith("EMP-", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(number[4..], out var value))
            {
                max = Math.Max(max, value);
            }
        }

        return $"EMP-{max + 1:D3}";
    }
}
