using System.Globalization;
using System.Security.Claims;
using System.Text;
using HRManagementSystem.Domain.Constants;
using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Domain.Settings;
using HRManagementSystem.Service.Attendance;
using HRManagementSystem.Service.Interfaces;
using HRManagementSystem.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace HRManagementSystem.Web.Controllers;

[Authorize(Policy = PolicyNames.ManagerOnly)]
public class DepartmentReportsController : Controller
{
    private readonly IDepartmentReportService _departmentReportService;
    private readonly IDepartmentService _departmentService;
    private readonly IEmployeeService _employeeService;
    private readonly AttendanceSettings _settings;

    public DepartmentReportsController(
        IDepartmentReportService departmentReportService,
        IDepartmentService departmentService,
        IEmployeeService employeeService,
        IOptions<AttendanceSettings> settings)
    {
        _departmentReportService = departmentReportService;
        _departmentService = departmentService;
        _employeeService = employeeService;
        _settings = settings.Value;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? year, int? month, CancellationToken cancellationToken)
    {
        var manager = await GetCurrentEmployeeAsync(cancellationToken);
        if (manager is null)
        {
            return RedirectToAction("AccessDenied", "Home");
        }

        var managedDepartment = await GetManagedDepartmentAsync(manager.Id, cancellationToken);
        if (managedDepartment is null)
        {
            return View(new DepartmentReportViewModel
            {
                ErrorMessage = "You are not assigned as a department manager."
            });
        }

        var workDate = AttendanceCalculator.GetWorkDate(DateTime.UtcNow, _settings);
        var selectedYear = year ?? workDate.Year;
        var selectedMonth = month ?? workDate.Month;

        var report = await _departmentReportService.GetDepartmentReportAsync(
            managedDepartment.Id,
            selectedYear,
            selectedMonth,
            cancellationToken);

        var model = MapViewModel(report);
        model.SuccessMessage = TempData["SuccessMessage"] as string;
        model.ErrorMessage = TempData["ErrorMessage"] as string;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Export(int? year, int? month, CancellationToken cancellationToken)
    {
        var manager = await GetCurrentEmployeeAsync(cancellationToken);
        if (manager is null)
        {
            return RedirectToAction("AccessDenied", "Home");
        }

        var managedDepartment = await GetManagedDepartmentAsync(manager.Id, cancellationToken);
        if (managedDepartment is null)
        {
            TempData["ErrorMessage"] = "You are not assigned as a department manager.";
            return RedirectToAction(nameof(Index));
        }

        var workDate = AttendanceCalculator.GetWorkDate(DateTime.UtcNow, _settings);
        var selectedYear = year ?? workDate.Year;
        var selectedMonth = month ?? workDate.Month;

        var report = await _departmentReportService.GetDepartmentReportAsync(
            managedDepartment.Id,
            selectedYear,
            selectedMonth,
            cancellationToken);

        var csv = BuildCsv(report);
        var fileName = $"{report.DepartmentCode}_{selectedYear}_{selectedMonth:D2}_report.csv";
        return File(Encoding.UTF8.GetBytes(csv), "text/csv", fileName);
    }

    private static DepartmentReportViewModel MapViewModel(DepartmentReportOverview report)
    {
        return new DepartmentReportViewModel
        {
            DepartmentName = report.DepartmentName,
            DepartmentCode = report.DepartmentCode,
            ManagerName = report.ManagerName,
            SelectedYear = report.Year,
            SelectedMonth = report.Month,
            PeriodDisplay = FormatPeriod(report.Year, report.Month),
            TeamSize = report.TeamSize,
            ActiveTeamMembers = report.ActiveTeamMembers,
            TotalActualHours = report.TotalActualHours,
            TotalLateMinutes = report.TotalLateMinutes,
            TotalOvertimeHours = report.TotalOvertimeHours,
            CompletedAttendanceDays = report.CompletedAttendanceDays,
            EmployeesWithAttendance = report.EmployeesWithAttendance,
            LeavePendingManagerReview = report.LeavePendingManagerReview,
            LeavePendingHr = report.LeavePendingHr,
            LeaveApprovedTotal = report.LeaveApprovedTotal,
            LeaveApprovedDaysThisMonth = report.LeaveApprovedDaysThisMonth,
            Employees = report.Employees.Select(e => new DepartmentEmployeeReportRowViewModel
            {
                EmployeeNumber = e.EmployeeNumber,
                EmployeeName = e.EmployeeName,
                IsActive = e.IsActive,
                CompletedDays = e.CompletedDays,
                TotalActualHours = e.TotalActualHours,
                TotalLateMinutes = e.TotalLateMinutes,
                TotalOvertimeHours = e.TotalOvertimeHours,
                LeaveRequestsTotal = e.LeaveRequestsTotal,
                LeavePendingReview = e.LeavePendingReview,
                LeaveApprovedDaysThisMonth = e.LeaveApprovedDaysThisMonth
            }).ToList()
        };
    }

    private static string BuildCsv(DepartmentReportOverview report)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"Department,{EscapeCsv(report.DepartmentName)} ({report.DepartmentCode})");
        builder.AppendLine($"Manager,{EscapeCsv(report.ManagerName)}");
        builder.AppendLine($"Period,{report.Year}-{report.Month:D2}");
        builder.AppendLine();
        builder.AppendLine("Summary,Value");
        builder.AppendLine($"Team Size,{report.TeamSize}");
        builder.AppendLine($"Active Members,{report.ActiveTeamMembers}");
        builder.AppendLine($"Total Hours,{report.TotalActualHours:0.00}");
        builder.AppendLine($"Late Minutes,{report.TotalLateMinutes}");
        builder.AppendLine($"Overtime Hours,{report.TotalOvertimeHours:0.00}");
        builder.AppendLine($"Leave Pending Manager Review,{report.LeavePendingManagerReview}");
        builder.AppendLine($"Leave Pending HR,{report.LeavePendingHr}");
        builder.AppendLine($"Leave Approved Days This Month,{report.LeaveApprovedDaysThisMonth:0.##}");
        builder.AppendLine();
        builder.AppendLine("Employee Number,Employee Name,Status,Attendance Days,Hours,Late Minutes,Overtime Hours,Leave Requests,Leave Pending,Approved Leave Days This Month");

        foreach (var employee in report.Employees)
        {
            builder.AppendLine(string.Join(",",
                EscapeCsv(employee.EmployeeNumber),
                EscapeCsv(employee.EmployeeName),
                employee.IsActive ? "Active" : "Inactive",
                employee.CompletedDays,
                employee.TotalActualHours.ToString("0.00"),
                employee.TotalLateMinutes,
                employee.TotalOvertimeHours.ToString("0.00"),
                employee.LeaveRequestsTotal,
                employee.LeavePendingReview,
                employee.LeaveApprovedDaysThisMonth.ToString("0.##")));
        }

        return builder.ToString();
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains('"') || value.Contains(',') || value.Contains('\n'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }

    private static string FormatPeriod(int year, int month)
        => $"{CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(month)} {year}";

    private async Task<Department?> GetManagedDepartmentAsync(int managerEmployeeId, CancellationToken cancellationToken)
    {
        var departments = await _departmentService.GetAllAsync(cancellationToken);
        return departments.FirstOrDefault(d => d.ManagerId == managerEmployeeId);
    }

    private async Task<Employee?> GetCurrentEmployeeAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        return await _employeeService.GetByUserIdAsync(userId, cancellationToken);
    }
}
