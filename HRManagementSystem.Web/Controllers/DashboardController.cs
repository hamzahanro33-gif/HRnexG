using HRManagementSystem.Domain.Constants;
using HRManagementSystem.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRManagementSystem.Web.Controllers;

[Authorize]
public class DashboardController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        if (User.IsInRole(RoleNames.Admin))
        {
            return RedirectToAction(nameof(Admin));
        }

        if (User.IsInRole(RoleNames.HR))
        {
            return RedirectToAction(nameof(HR));
        }

        if (User.IsInRole(RoleNames.Manager))
        {
            return RedirectToAction(nameof(Manager));
        }

        if (User.IsInRole(RoleNames.Employee))
        {
            return RedirectToAction(nameof(Employee));
        }

        return RedirectToAction("AccessDenied", "Home");
    }

    [Authorize(Policy = PolicyNames.AdminOnly)]
    public IActionResult Admin()
    {
        return View("RoleDashboard", BuildViewModel(
            "Admin Dashboard",
            "Full system oversight across departments, users, and payroll automation.",
            [
                new() { Title = "User Management", Description = "Manage accounts, roles, and access control.", Icon = "bi-shield-lock", Status = "Active", LinkUrl = "/UserManagement" },
                new() { Title = "Departments", Description = "Configure organizational units and managers.", Icon = "bi-building", Status = "Active", LinkUrl = "/Department" },
                new() { Title = "Employees", Description = "Create profiles, assign departments, and manage salaries.", Icon = "bi-people", Status = "Active", LinkUrl = "/Employee" },
                new() { Title = "System Reports", Description = "Review organization-wide workforce and payroll summaries.", Icon = "bi-bar-chart-line", Status = "Active", LinkUrl = "/Reports" },
                new() { Title = "Payroll Management", Description = "Review timecards and process monthly payroll.", Icon = "bi-cash-stack", Status = "Active", LinkUrl = "/Payroll/HrIndex" },
                new() { Title = "Attendance Overview", Description = "Review organization-wide attendance records.", Icon = "bi-clock-history", Status = "Active", LinkUrl = "/Attendance/HrIndex" },
                new() { Title = "Leave Approval", Description = "Final HR validation for manager-approved requests.", Icon = "bi-calendar-check", Status = "Active", LinkUrl = "/Leave/HrIndex" }
            ]));
    }

    [Authorize(Policy = PolicyNames.HROnly)]
    public IActionResult HR()
    {
        return View("RoleDashboard", BuildViewModel(
            "HR Dashboard",
            "Operational workforce management, salary adjustments, and final leave validation.",
            [
                new() { Title = "Employees", Description = "Create profiles, assign departments, and manage salaries.", Icon = "bi-people", Status = "Active", LinkUrl = "/Employee" },
                new() { Title = "Leave Approval", Description = "Final HR validation for manager-approved requests.", Icon = "bi-calendar-check", Status = "Active", LinkUrl = "/Leave/HrIndex" },
                new() { Title = "Payroll Processing", Description = "Generate payroll from finalized monthly timecards.", Icon = "bi-wallet2", Status = "Active", LinkUrl = "/Payroll/HrIndex" },
                new() { Title = "Attendance Overview", Description = "Review organization-wide clock-in/out records and monthly totals.", Icon = "bi-clock-history", Status = "Active", LinkUrl = "/Attendance/HrIndex" },
                new() { Title = "Departments", Description = "Configure organizational units and assign department managers.", Icon = "bi-building", Status = "Active", LinkUrl = "/Department" }
            ]));
    }

    [Authorize(Policy = PolicyNames.ManagerOnly)]
    public IActionResult Manager()
    {
        return View("RoleDashboard", BuildViewModel(
            "Manager Dashboard",
            "Review attendance and approve leave requests for your department team.",
            [
                new() { Title = "Team Overview", Description = "View employees assigned to your department.", Icon = "bi-diagram-3", Status = "Active", LinkUrl = "/Employee/Team" },
                new() { Title = "Leave Requests", Description = "Approve or reject pending leave and departure requests.", Icon = "bi-envelope-check", Status = "Active", LinkUrl = "/Leave/ManagerIndex" },
                new() { Title = "Attendance Review", Description = "Monitor daily attendance and lateness trends.", Icon = "bi-clock-history", Status = "Active", LinkUrl = "/Attendance/ManagerIndex" },
                new() { Title = "Department Reports", Description = "Export monthly summaries for your unit.", Icon = "bi-file-earmark-text", Status = "Active", LinkUrl = "/DepartmentReports" }
            ]));
    }

    [Authorize(Policy = PolicyNames.EmployeeOnly)]
    public IActionResult Employee()
    {
        return View("RoleDashboard", BuildViewModel(
            "Employee Portal",
            "Clock in/out, view payslips, and submit leave or departure requests.",
            [
                new() { Title = "Clock In / Out", Description = "Register daily attendance with timezone-aware timestamps.", Icon = "bi-stopwatch", Status = "Active", LinkUrl = "/Attendance" },
                new() { Title = "My Payslips", Description = "View monthly payroll slips and deductions.", Icon = "bi-receipt", Status = "Active", LinkUrl = "/Payroll" },
                new() { Title = "Leave Requests", Description = "Submit annual, sick, or short-term departure requests.", Icon = "bi-calendar-plus", Status = "Active", LinkUrl = "/Leave" },
                new() { Title = "My Profile", Description = "Review your employment details and leave balances.", Icon = "bi-person-circle", Status = "Active", LinkUrl = "/Employee/Profile" }
            ]));
    }

    private static DashboardViewModel BuildViewModel(
        string roleTitle,
        string welcomeMessage,
        IReadOnlyList<DashboardModuleCard> modules)
    {
        return new DashboardViewModel
        {
            RoleTitle = roleTitle,
            WelcomeMessage = welcomeMessage,
            Modules = modules
        };
    }
}
