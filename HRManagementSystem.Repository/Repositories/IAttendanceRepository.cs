using HRManagementSystem.Domain.Entities;

namespace HRManagementSystem.Repository.Repositories;

public interface IAttendanceRepository : IRepository<AttendanceRecord>
{
    Task<AttendanceRecord?> GetOpenSessionAsync(int employeeId, CancellationToken cancellationToken = default);
    Task<AttendanceRecord?> GetByWorkDateAsync(int employeeId, DateOnly workDate, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AttendanceRecord>> GetByEmployeeAndMonthAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AttendanceRecord>> GetTrackedByEmployeeAndMonthAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AttendanceRecord>> GetByMonthWithEmployeesAsync(
        int year,
        int month,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceRecord>> GetByMonthForDepartmentAsync(
        int departmentId,
        int year,
        int month,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AttendanceRecord>> GetUnassignedForMonthAsync(
        int employeeId,
        int year,
        int month,
        CancellationToken cancellationToken = default);
}
