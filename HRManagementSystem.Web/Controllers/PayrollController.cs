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
public class PayrollController : Controller
{
    private readonly IPayrollService _payrollService;
    private readonly ITimecardService _timecardService;
    private readonly IEmployeeService _employeeService;
    private readonly AttendanceSettings _settings;

    public PayrollController(
        IPayrollService payrollService,
        ITimecardService timecardService,
        IEmployeeService employeeService,
        IOptions<AttendanceSettings> settings)
    {
        _payrollService = payrollService;
        _timecardService = timecardService;
        _employeeService = employeeService;
        _settings = settings.Value;
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpGet]
    public async Task<IActionResult> HrIndex(int? year, int? month, CancellationToken cancellationToken)
    {
        var (selectedYear, selectedMonth) = ResolvePeriod(year, month);
        var overview = await _payrollService.GetHrPeriodOverviewAsync(selectedYear, selectedMonth, cancellationToken);

        var model = new HrPayrollViewModel
        {
            SelectedYear = selectedYear,
            SelectedMonth = selectedMonth,
            PeriodDisplay = FormatPeriod(selectedYear, selectedMonth),
            ActiveEmployees = overview.ActiveEmployees,
            EmployeesWithAttendance = overview.EmployeesWithAttendance,
            DraftTimecards = overview.DraftTimecards,
            FinalizedWithoutPayroll = overview.FinalizedWithoutPayroll,
            ProcessedPayrolls = overview.ProcessedPayrolls,
            TotalNetPayroll = overview.TotalNetPayroll,
            Rows = overview.Rows.Select(MapHrRow).ToList(),
            SuccessMessage = TempData["SuccessMessage"] as string,
            ErrorMessage = TempData["ErrorMessage"] as string
        };

        return View(model);
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveOvertime(int timecardId, decimal approvedHours, int year, int month, CancellationToken cancellationToken)
    {
        try
        {
            await _timecardService.ApproveOvertimeAsync(timecardId, approvedHours, cancellationToken);
            TempData["SuccessMessage"] = "Approved overtime hours saved to the draft timecard.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        return RedirectToAction(nameof(HrIndex), new { year, month });
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncAllTimecards(int year, int month, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _timecardService.SyncTimecardsForPeriodAsync(year, month, cancellationToken);
            TempData["SuccessMessage"] = string.Join(" ", result.Messages);
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(HrIndex), new { year, month });
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SyncTimecard(int employeeId, int year, int month, CancellationToken cancellationToken)
    {
        try
        {
            await _timecardService.SyncDraftTimecardAsync(employeeId, year, month, cancellationToken);
            TempData["SuccessMessage"] = "Draft timecard generated from attendance records.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(HrIndex), new { year, month });
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FinalizeAllTimecards(int year, int month, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _timecardService.FinalizeDraftTimecardsForPeriodAsync(year, month, cancellationToken);
            TempData["SuccessMessage"] = string.Join(" ", result.Messages);
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(HrIndex), new { year, month });
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FinalizeTimecard(int timecardId, int year, int month, CancellationToken cancellationToken)
    {
        try
        {
            await _timecardService.FinalizeTimecardAsync(timecardId, cancellationToken);
            TempData["SuccessMessage"] = "Timecard finalized. Attendance for this month is now locked for payroll.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(HrIndex), new { year, month });
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProcessAllPayroll(int year, int month, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _payrollService.ProcessPayrollForPeriodAsync(year, month, cancellationToken);
            TempData["SuccessMessage"] = string.Join(" ", result.Messages);
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(HrIndex), new { year, month });
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProcessPayroll(int timecardId, int year, int month, CancellationToken cancellationToken)
    {
        try
        {
            var payroll = await _payrollService.ProcessPayrollFromTimecardAsync(timecardId, cancellationToken);
            TempData["SuccessMessage"] =
                $"Payroll generated. Net salary: {payroll.NetSalary:C} (base {payroll.BaseSalarySnapshot:C}, late -{payroll.LateDeduction:C}, absence -{payroll.AbsenceDeduction:C}, overtime +{payroll.OvertimePay:C}).";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(HrIndex), new { year, month });
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpGet]
    public async Task<IActionResult> HrDetails(int id, CancellationToken cancellationToken)
    {
        var payroll = await _payrollService.GetWithDetailsAsync(id, cancellationToken);
        if (payroll is null)
        {
            return NotFound();
        }

        return View("Details", MapPayslipDetails(payroll, isHrView: true));
    }

    [Authorize(Policy = PolicyNames.EmployeeOnly)]
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var employee = await GetCurrentEmployeeAsync(cancellationToken);
        if (employee is null)
        {
            return RedirectToAction("AccessDenied", "Home");
        }

        var payslips = await _payrollService.GetPayslipsForEmployeeAsync(employee.Id, cancellationToken);

        var model = new EmployeePayslipsViewModel
        {
            EmployeeName = employee.FullName,
            EmployeeNumber = employee.EmployeeNumber,
            Payslips = payslips.Select(p => new PayslipListItemViewModel
            {
                Id = p.Id,
                Year = p.Year,
                Month = p.Month,
                PeriodDisplay = FormatPeriod(p.Year, p.Month),
                NetSalary = p.NetSalary,
                Status = p.Status.ToString(),
                ProcessedAt = p.ProcessedAt
            }).ToList(),
            SuccessMessage = TempData["SuccessMessage"] as string,
            ErrorMessage = TempData["ErrorMessage"] as string
        };

        return View(model);
    }

    [Authorize(Policy = PolicyNames.EmployeeOnly)]
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var employee = await GetCurrentEmployeeAsync(cancellationToken);
        if (employee is null)
        {
            return RedirectToAction("AccessDenied", "Home");
        }

        var payroll = await _payrollService.GetWithDetailsAsync(id, cancellationToken);
        if (payroll is null || payroll.EmployeeId != employee.Id)
        {
            return NotFound();
        }

        return View(MapPayslipDetails(payroll, isHrView: false));
    }

    private (int Year, int Month) ResolvePeriod(int? year, int? month)
    {
        var workDate = AttendanceCalculator.GetWorkDate(DateTime.UtcNow, _settings);
        return (year ?? workDate.Year, month ?? workDate.Month);
    }

    private static string FormatPeriod(int year, int month)
        => $"{CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(month)} {year}";

    private static HrPayrollRowViewModel MapHrRow(HrPayrollEmployeeRow row)
    {
        var timecardStatusDisplay = row.TimecardStatus switch
        {
            "Draft" => "Draft",
            "Finalized" => "Finalized",
            _ when row.CompletedAttendanceDays == 0 => "No attendance",
            _ => "Awaiting generation"
        };

        return new HrPayrollRowViewModel
        {
            EmployeeId = row.EmployeeId,
            EmployeeNumber = row.EmployeeNumber,
            EmployeeName = row.EmployeeName,
            DepartmentName = row.DepartmentName,
            BaseSalary = row.BaseSalary,
            CompletedAttendanceDays = row.CompletedAttendanceDays,
            TimecardId = row.TimecardId,
            TimecardStatus = row.TimecardStatus,
            TimecardStatusDisplay = timecardStatusDisplay,
            TotalActualHours = row.TotalActualHours,
            TotalOvertimeHours = row.TotalOvertimeHours,
            TotalLateMinutes = row.TotalLateMinutes,
            UnexcusedAbsences = row.UnexcusedAbsences,
            ApprovedOvertimeHours = row.ApprovedOvertimeHours,
            PayrollId = row.PayrollId,
            PayrollStatus = row.PayrollStatus,
            NetSalary = row.NetSalary,
            CanSyncTimecard = row.CompletedAttendanceDays > 0
                && row.TimecardStatus != TimecardStatus.Finalized.ToString(),
            CanFinalizeTimecard = row.TimecardStatus == TimecardStatus.Draft.ToString(),
            CanProcessPayroll = row.TimecardStatus == TimecardStatus.Finalized.ToString()
                && row.PayrollStatus == "None"
        };
    }

    private static PayslipDetailsViewModel MapPayslipDetails(PayrollRecord payroll, bool isHrView)
    {
        return new PayslipDetailsViewModel
        {
            Id = payroll.Id,
            Year = payroll.Year,
            Month = payroll.Month,
            PeriodDisplay = FormatPeriod(payroll.Year, payroll.Month),
            EmployeeName = payroll.Employee.FullName,
            EmployeeNumber = payroll.Employee.EmployeeNumber,
            DepartmentName = payroll.Employee.Department?.Name ?? "Unassigned",
            Status = payroll.Status.ToString(),
            ProcessedAt = payroll.ProcessedAt,
            BaseSalarySnapshot = payroll.BaseSalarySnapshot,
            GrossSalary = payroll.GrossSalary,
            LateDeduction = payroll.LateDeduction,
            AbsenceDeduction = payroll.AbsenceDeduction,
            OvertimePay = payroll.OvertimePay,
            OtherDeductions = payroll.OtherDeductions,
            OtherAdditions = payroll.OtherAdditions,
            NetSalary = payroll.NetSalary,
            TotalActualHours = payroll.Timecard.TotalActualHours,
            TotalLateMinutes = payroll.Timecard.TotalLateMinutes,
            UnexcusedAbsences = payroll.Timecard.UnexcusedAbsences,
            ApprovedOvertimeHours = payroll.Timecard.ApprovedOvertimeHours,
            IsHrView = isHrView
        };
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
