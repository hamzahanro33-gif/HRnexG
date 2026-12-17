namespace HRManagementSystem.Service.Interfaces;

public interface IReportService
{
    Task<SystemReportOverview> GetSystemOverviewAsync(int year, int month, CancellationToken cancellationToken = default);
}
