using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Repository.Data;
using Microsoft.EntityFrameworkCore;

namespace HRManagementSystem.Repository.Repositories;

public class DepartmentRepository : Repository<Department>, IDepartmentRepository
{
    public DepartmentRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Department?> GetWithEmployeesAsync(int id, CancellationToken cancellationToken = default)
        => await DbSet
            .Include(d => d.Manager)
            .Include(d => d.Employees)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Department>> GetAllWithManagerAsync(CancellationToken cancellationToken = default)
        => await DbSet
            .AsNoTracking()
            .Include(d => d.Manager)
            .Include(d => d.Employees)
            .OrderBy(d => d.Name)
            .ToListAsync(cancellationToken);

    public async Task<bool> ExistsByCodeAsync(
        string code,
        int? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = code.Trim().ToUpperInvariant();
        var query = DbSet.Where(d => d.Code.ToUpper() == normalized);
        if (excludeId.HasValue)
        {
            query = query.Where(d => d.Id != excludeId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<string> GetNextDepartmentCodeAsync(CancellationToken cancellationToken = default)
    {
        var codes = await DbSet
            .AsNoTracking()
            .Select(d => d.Code)
            .ToListAsync(cancellationToken);

        var max = 0;
        foreach (var code in codes)
        {
            if (code.Length > 5
                && code.StartsWith("DEPT-", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(code[5..], out var value))
            {
                max = Math.Max(max, value);
            }
        }

        return $"DEPT-{max + 1:D3}";
    }
}
