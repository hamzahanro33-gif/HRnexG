using System.Globalization;
using System.Security.Claims;
using HRManagementSystem.Domain.Constants;
using HRManagementSystem.Domain.Identity;
using HRManagementSystem.Domain.Settings;
using HRManagementSystem.Service.Attendance;
using HRManagementSystem.Service.Interfaces;
using HRManagementSystem.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace HRManagementSystem.Web.Controllers;

[Authorize(Policy = PolicyNames.AdminOnly)]
public class ReportsController : Controller
{
    private readonly IReportService _reportService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AttendanceSettings _settings;

    public ReportsController(
        IReportService reportService,
        UserManager<ApplicationUser> userManager,
        IOptions<AttendanceSettings> settings)
    {
        _reportService = reportService;
        _userManager = userManager;
        _settings = settings.Value;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? year, int? month, CancellationToken cancellationToken)
    {
        var workDate = AttendanceCalculator.GetWorkDate(DateTime.UtcNow, _settings);
        var selectedYear = year ?? workDate.Year;
        var selectedMonth = month ?? workDate.Month;

        var overview = await _reportService.GetSystemOverviewAsync(selectedYear, selectedMonth, cancellationToken);
        var userStats = await BuildUserStatsAsync(cancellationToken);

        var model = new SystemReportsViewModel
        {
            SelectedYear = selectedYear,
            SelectedMonth = selectedMonth,
            PeriodDisplay = FormatPeriod(selectedYear, selectedMonth),
            TotalEmployees = overview.Workforce.TotalEmployees,
            ActiveEmployees = overview.Workforce.ActiveEmployees,
            InactiveEmployees = overview.Workforce.InactiveEmployees,
            TotalUsers = userStats.TotalUsers,
            ActiveUsers = userStats.ActiveUsers,
            UsersWithoutEmployeeProfile = userStats.UsersWithoutEmployeeProfile,
            AdminUsers = userStats.AdminUsers,
            HrUsers = userStats.HrUsers,
            ManagerUsers = userStats.ManagerUsers,
            EmployeeRoleUsers = userStats.EmployeeRoleUsers,
            LeavePendingManager = overview.Leave.PendingManagerReview,
            LeavePendingHr = overview.Leave.PendingHrApproval,
            LeaveApproved = overview.Leave.HrApproved,
            LeaveRejected = overview.Leave.Rejected,
            LeaveTotal = overview.Leave.TotalRequests,
            LeaveApprovedDaysThisMonth = overview.Leave.ApprovedDaysThisMonth,
            AttendanceTotalHours = overview.Attendance.TotalActualHours,
            AttendanceLateMinutes = overview.Attendance.TotalLateMinutes,
            AttendanceOvertimeHours = overview.Attendance.TotalOvertimeHours,
            AttendanceCompletedDays = overview.Attendance.CompletedDays,
            AttendanceEmployeesWithRecords = overview.Attendance.EmployeesWithAttendance,
            PayrollDraftTimecards = overview.Payroll.DraftTimecards,
            PayrollReadyToProcess = overview.Payroll.FinalizedWithoutPayroll,
            PayrollProcessed = overview.Payroll.ProcessedPayrolls,
            PayrollTotalNet = overview.Payroll.TotalNetPayroll,
            Departments = overview.Departments.Select(d => new DepartmentReportRowViewModel
            {
                Code = d.Code,
                Name = d.Name,
                ManagerName = d.ManagerName,
                EmployeeCount = d.EmployeeCount,
                ActiveEmployeeCount = d.ActiveEmployeeCount,
                IsActive = d.IsActive
            }).ToList(),
            RecentActivity = overview.RecentActivity.Select(a => new RecentActivityRowViewModel
            {
                OccurredAt = a.OccurredAt,
                Category = a.Category,
                Description = a.Description
            }).ToList(),
            SuccessMessage = TempData["SuccessMessage"] as string,
            ErrorMessage = TempData["ErrorMessage"] as string
        };

        return View(model);
    }

    private async Task<(int TotalUsers, int ActiveUsers, int UsersWithoutEmployeeProfile, int AdminUsers, int HrUsers, int ManagerUsers, int EmployeeRoleUsers)> BuildUserStatsAsync(
        CancellationToken cancellationToken)
    {
        var users = await _userManager.Users
            .Include(u => u.Employee)
            .ToListAsync(cancellationToken);

        var adminUsers = 0;
        var hrUsers = 0;
        var managerUsers = 0;
        var employeeRoleUsers = 0;

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains(RoleNames.Admin))
            {
                adminUsers++;
            }
            else if (roles.Contains(RoleNames.HR))
            {
                hrUsers++;
            }
            else if (roles.Contains(RoleNames.Manager))
            {
                managerUsers++;
            }
            else if (roles.Contains(RoleNames.Employee))
            {
                employeeRoleUsers++;
            }
        }

        return (
            users.Count,
            users.Count(u => u.IsActive),
            users.Count(u => u.Employee is null),
            adminUsers,
            hrUsers,
            managerUsers,
            employeeRoleUsers);
    }

    private static string FormatPeriod(int year, int month)
        => $"{CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(month)} {year}";
}
