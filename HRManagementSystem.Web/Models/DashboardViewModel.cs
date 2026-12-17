namespace HRManagementSystem.Web.Models;

public class DashboardViewModel
{
    public string RoleTitle { get; set; } = string.Empty;
    public string WelcomeMessage { get; set; } = string.Empty;
    public IReadOnlyList<DashboardModuleCard> Modules { get; set; } = [];
}

public class DashboardModuleCard
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = "bi-grid";
    public string Status { get; set; } = "Coming Soon";
    public string? LinkUrl { get; set; }
}
