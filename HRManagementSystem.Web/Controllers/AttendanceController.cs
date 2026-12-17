using System.Globalization;
using System.Security.Claims;
using HRManagementSystem.Domain.Constants;
using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Domain.Enums;
using HRManagementSystem.Domain.Settings;
using HRManagementSystem.Service.Attendance;
using HRManagementSystem.Service.Interfaces;
using HRManagementSystem.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace HRManagementSystem.Web.Controllers;

[Authorize]
public class AttendanceController : Controller
{
    private readonly IAttendanceService _attendanceService;
    private readonly IEmployeeService _employeeService;
    private readonly IDepartmentService _departmentService;
    private readonly AttendanceSettings _settings;

    public AttendanceController(
        IAttendanceService attendanceService,
        IEmployeeService employeeService,
        IDepartmentService departmentService,
        IOptions<AttendanceSettings> settings)
    {
        _attendanceService = attendanceService;
        _employeeService = employeeService;
        _departmentService = departmentService;
        _settings = settings.Value;
    }

    [Authorize(Policy = PolicyNames.EmployeeOnly)]
    [HttpGet]
    public async Task<IActionResult> Index(int? year, int? month, CancellationToken cancellationToken)
    {
        var employee = await GetCurrentEmployeeAsync(cancellationToken);
        if (employee is null)
        {
            return RedirectToAction("AccessDenied", "Home");
        }

        var now = DateTime.UtcNow;
        var selectedYear = year ?? AttendanceCalculator.GetWorkDate(now, _settings).Year;
        var selectedMonth = month ?? AttendanceCalculator.GetWorkDate(now, _settings).Month;

        var todayRecord = await _attendanceService.GetTodayRecordAsync(employee.Id, cancellationToken);
        var openSession = await _attendanceService.GetOpenSessionAsync(employee.Id, cancellationToken);
        var monthlyRecords = await _attendanceService.GetMonthlyRecordsAsync(employee.Id, selectedYear, selectedMonth, cancellationToken);
        var summary = await _attendanceService.GetEmployeeSummaryAsync(employee.Id, selectedYear, selectedMonth, cancellationToken);

        var localNow = AttendanceCalculator.ToCompanyLocal(now, _settings);

        var model = new EmployeeAttendanceViewModel
        {
            EmployeeName = employee.FullName,
            DepartmentName = employee.Department?.Name ?? "Unassigned",
            CompanyTimeZoneId = _settings.CompanyTimeZoneId,
            LocalTimeDisplay = localNow.ToString("dddd, dd MMM yyyy HH:mm"),
            WorkDayStartTime = _settings.WorkDayStartTime,
            LateGracePeriodMinutes = _settings.LateGracePeriodMinutes,
            StandardDailyHours = _settings.StandardDailyHours,
            CanClockIn = openSession is null && todayRecord is null,
            CanClockOut = openSession is not null,
            HasCompletedToday = todayRecord?.ClockOutAt is not null,
            TodayRecord = MapRecord(todayRecord ?? openSession),
            MonthlySummary = MapSummary(summary),
            MonthlyRecords = monthlyRecords.Select(MapRecord).ToList(),
            SelectedYear = selectedYear,
            SelectedMonth = selectedMonth,
            SuccessMessage = TempData["SuccessMessage"] as string,
            ErrorMessage = TempData["ErrorMessage"] as string
        };

        return View(model);
    }

    [Authorize(Policy = PolicyNames.EmployeeOnly)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClockIn(CancellationToken cancellationToken)
    {
        var employee = await GetCurrentEmployeeAsync(cancellationToken);
        if (employee is null)
        {
            return RedirectToAction("AccessDenied", "Home");
        }

        try
        {
            await _attendanceService.ClockInAsync(employee.Id, cancellationToken: cancellationToken);
            TempData["SuccessMessage"] = "Clock-in recorded successfully.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = PolicyNames.EmployeeOnly)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClockOut(CancellationToken cancellationToken)
    {
        var employee = await GetCurrentEmployeeAsync(cancellationToken);
        if (employee is null)
        {
            return RedirectToAction("AccessDenied", "Home");
        }

        try
        {
            var record = await _attendanceService.ClockOutAsync(employee.Id, cancellationToken: cancellationToken);
            TempData["SuccessMessage"] =
                $"Clock-out recorded. Worked {record.ActualHoursWorked:0.00} hrs, late {record.LateMinutes} min, overtime {record.OvertimeHours:0.00} hrs.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpGet]
    public async Task<IActionResult> HrIndex(int? year, int? month, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var workDate = AttendanceCalculator.GetWorkDate(now, _settings);
        var selectedYear = year ?? workDate.Year;
        var selectedMonth = month ?? workDate.Month;

        var records = await _attendanceService.GetMonthlyRecordsForHrAsync(selectedYear, selectedMonth, cancellationToken);
        var completed = records.Where(r => r.ClockOutAt.HasValue).ToList();

        var model = new HrAttendanceViewModel
        {
            SelectedYear = selectedYear,
            SelectedMonth = selectedMonth,
            CompanyTimeZoneId = _settings.CompanyTimeZoneId,
            OrganizationSummary = new AttendanceSummaryViewModel
            {
                TotalActualHours = completed.Sum(r => r.ActualHoursWorked),
                TotalLateMinutes = completed.Sum(r => r.LateMinutes),
                TotalOvertimeHours = completed.Sum(r => r.OvertimeHours),
                CompletedDays = completed.Count
            },
            Records = records.Select(r => new HrAttendanceRowViewModel
            {
                EmployeeNumber = r.Employee.EmployeeNumber,
                EmployeeName = r.Employee.FullName,
                DepartmentName = r.Employee.Department?.Name ?? "Unassigned",
                WorkDate = r.WorkDate,
                ClockInAt = r.ClockInAt,
                ClockOutAt = r.ClockOutAt,
                ActualHoursWorked = r.ActualHoursWorked,
                LateMinutes = r.LateMinutes,
                OvertimeHours = r.OvertimeHours,
                Status = r.Status.ToString()
            }).ToList(),
            SuccessMessage = TempData["SuccessMessage"] as string,
            ErrorMessage = TempData["ErrorMessage"] as string
        };

        return View(model);
    }

    [Authorize(Policy = PolicyNames.ManagerOnly)]
    [HttpGet]
    public async Task<IActionResult> ManagerIndex(int? year, int? month, CancellationToken cancellationToken)
    {
        var manager = await GetCurrentEmployeeAsync(cancellationToken);
        if (manager is null)
        {
            return RedirectToAction("AccessDenied", "Home");
        }

        var managedDepartment = await GetManagedDepartmentAsync(manager.Id, cancellationToken);
        if (managedDepartment is null)
        {
            return View(new ManagerAttendanceViewModel
            {
                ErrorMessage = "You are not assigned as a department manager."
            });
        }

        var workDate = AttendanceCalculator.GetWorkDate(DateTime.UtcNow, _settings);
        var selectedYear = year ?? workDate.Year;
        var selectedMonth = month ?? workDate.Month;

        var records = await _attendanceService.GetMonthlyRecordsForDepartmentAsync(
            managedDepartment.Id,
            selectedYear,
            selectedMonth,
            cancellationToken);
        var completed = records.Where(r => r.ClockOutAt.HasValue).ToList();

        var employeeSummaries = completed
            .GroupBy(r => r.EmployeeId)
            .Select(g =>
            {
                var employee = g.First().Employee;
                return new ManagerAttendanceEmployeeSummaryViewModel
                {
                    EmployeeNumber = employee.EmployeeNumber,
                    EmployeeName = employee.FullName,
                    CompletedDays = g.Count(),
                    TotalActualHours = g.Sum(r => r.ActualHoursWorked),
                    TotalLateMinutes = g.Sum(r => r.LateMinutes),
                    TotalOvertimeHours = g.Sum(r => r.OvertimeHours)
                };
            })
            .OrderByDescending(e => e.TotalLateMinutes)
            .ThenBy(e => e.EmployeeName)
            .ToList();

        var model = new ManagerAttendanceViewModel
        {
            DepartmentName = managedDepartment.Name,
            SelectedYear = selectedYear,
            SelectedMonth = selectedMonth,
            PeriodDisplay = FormatPeriod(selectedYear, selectedMonth),
            CompanyTimeZoneId = _settings.CompanyTimeZoneId,
            DepartmentSummary = new AttendanceSummaryViewModel
            {
                TotalActualHours = completed.Sum(r => r.ActualHoursWorked),
                TotalLateMinutes = completed.Sum(r => r.LateMinutes),
                TotalOvertimeHours = completed.Sum(r => r.OvertimeHours),
                CompletedDays = completed.Count
            },
            EmployeeSummaries = employeeSummaries,
            Records = records.Select(r => new HrAttendanceRowViewModel
            {
                EmployeeNumber = r.Employee.EmployeeNumber,
                EmployeeName = r.Employee.FullName,
                DepartmentName = r.Employee.Department?.Name ?? managedDepartment.Name,
                WorkDate = r.WorkDate,
                ClockInAt = r.ClockInAt,
                ClockOutAt = r.ClockOutAt,
                ActualHoursWorked = r.ActualHoursWorked,
                LateMinutes = r.LateMinutes,
                OvertimeHours = r.OvertimeHours,
                Status = r.Status.ToString()
            }).ToList(),
            SuccessMessage = TempData["SuccessMessage"] as string,
            ErrorMessage = TempData["ErrorMessage"] as string
        };

        return View(model);
    }

    private async Task<Department?> GetManagedDepartmentAsync(int managerEmployeeId, CancellationToken cancellationToken)
    {
        var departments = await _departmentService.GetAllAsync(cancellationToken);
        return departments.FirstOrDefault(d => d.ManagerId == managerEmployeeId);
    }

    private static string FormatPeriod(int year, int month)
        => $"{CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(month)} {year}";

    private async Task<Employee?> GetCurrentEmployeeAsync(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        return await _employeeService.GetByUserIdAsync(userId, cancellationToken);
    }

    private static AttendanceRecordViewModel MapRecord(AttendanceRecord? record)
    {
        if (record is null)
        {
            return new AttendanceRecordViewModel();
        }

        return new AttendanceRecordViewModel
        {
            WorkDate = record.WorkDate,
            ClockInAt = record.ClockInAt,
            ClockOutAt = record.ClockOutAt,
            ActualHoursWorked = record.ActualHoursWorked,
            LateMinutes = record.LateMinutes,
            OvertimeHours = record.OvertimeHours,
            Status = record.Status.ToString(),
            IsLinkedToTimecard = record.TimecardId.HasValue
        };
    }

    private static AttendanceSummaryViewModel MapSummary(EmployeeAttendanceSummary summary)
    {
        return new AttendanceSummaryViewModel
        {
            TotalActualHours = summary.TotalActualHours,
            TotalLateMinutes = summary.TotalLateMinutes,
            TotalOvertimeHours = summary.TotalOvertimeHours,
            CompletedDays = summary.CompletedDays,
            HasDraftTimecard = summary.HasDraftTimecard,
            HasFinalizedTimecard = summary.HasFinalizedTimecard
        };
    }
}
