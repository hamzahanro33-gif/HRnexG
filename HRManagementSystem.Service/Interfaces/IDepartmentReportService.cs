namespace HRManagementSystem.Service.Interfaces;

public interface IDepartmentReportService
{
    Task<DepartmentReportOverview> GetDepartmentReportAsync(
        int departmentId,
        int year,
        int month,
        CancellationToken cancellationToken = default);
}
