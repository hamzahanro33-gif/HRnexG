using System.Security.Claims;
using HRManagementSystem.Domain.Constants;
using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Domain.Enums;
using HRManagementSystem.Service.Interfaces;
using HRManagementSystem.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRManagementSystem.Web.Controllers;

[Authorize]
public class LeaveController : Controller
{
    private readonly ILeaveRequestService _leaveRequestService;
    private readonly IEmployeeService _employeeService;

    public LeaveController(
        ILeaveRequestService leaveRequestService,
        IEmployeeService employeeService)
    {
        _leaveRequestService = leaveRequestService;
        _employeeService = employeeService;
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

        var requests = await _leaveRequestService.GetByEmployeeIdAsync(employee.Id, cancellationToken);

        var model = new EmployeeLeaveViewModel
        {
            EmployeeName = employee.FullName,
            AnnualLeaveBalance = employee.AnnualLeaveBalance,
            SickLeaveBalance = employee.SickLeaveBalance,
            SubmitForm = new SubmitLeaveFormViewModel(),
            Requests = requests.Select(r => MapLeaveItem(r)).ToList(),
            LeaveTypeOptions = BuildLeaveTypeOptions(),
            SuccessMessage = TempData["SuccessMessage"] as string,
            ErrorMessage = TempData["ErrorMessage"] as string
        };

        return View(model);
    }

    [Authorize(Policy = PolicyNames.EmployeeOnly)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(
        [Bind(Prefix = "SubmitForm")] SubmitLeaveFormViewModel form,
        CancellationToken cancellationToken)
    {
        var employee = await GetCurrentEmployeeAsync(cancellationToken);
        if (employee is null)
        {
            return RedirectToAction("AccessDenied", "Home");
        }

        if (!ModelState.IsValid)
        {
            var requests = await _leaveRequestService.GetByEmployeeIdAsync(employee.Id, cancellationToken);
            return View("Index", new EmployeeLeaveViewModel
            {
                EmployeeName = employee.FullName,
                AnnualLeaveBalance = employee.AnnualLeaveBalance,
                SickLeaveBalance = employee.SickLeaveBalance,
                SubmitForm = form,
                Requests = requests.Select(r => MapLeaveItem(r)).ToList(),
                LeaveTypeOptions = BuildLeaveTypeOptions(),
                ErrorMessage = "Please correct the highlighted fields and try again."
            });
        }

        try
        {
            await _leaveRequestService.SubmitAsync(
                employee.Id,
                form.LeaveType,
                form.StartDate,
                form.EndDate,
                form.Reason,
                cancellationToken);

            TempData["SuccessMessage"] = "Leave request submitted and sent to your department manager for review.";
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
    public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
    {
        var employee = await GetCurrentEmployeeAsync(cancellationToken);
        if (employee is null)
        {
            return RedirectToAction("AccessDenied", "Home");
        }

        try
        {
            await _leaveRequestService.CancelAsync(id, employee.Id, cancellationToken);
            TempData["SuccessMessage"] = "Leave request cancelled.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = PolicyNames.ManagerOnly)]
    [HttpGet]
    public async Task<IActionResult> ManagerIndex(CancellationToken cancellationToken)
    {
        var manager = await GetCurrentEmployeeAsync(cancellationToken);
        if (manager is null)
        {
            return RedirectToAction("AccessDenied", "Home");
        }

        var pending = await _leaveRequestService.GetPendingForManagerAsync(manager.Id, cancellationToken);

        return View(new ManagerLeaveViewModel
        {
            ManagerName = manager.FullName,
            PendingRequests = pending.Select(r => MapReviewItem(r)).ToList(),
            SuccessMessage = TempData["SuccessMessage"] as string,
            ErrorMessage = TempData["ErrorMessage"] as string
        });
    }

    [Authorize(Policy = PolicyNames.ManagerOnly)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ManagerApprove(int id, string? comments, CancellationToken cancellationToken)
    {
        var manager = await GetCurrentEmployeeAsync(cancellationToken);
        if (manager is null)
        {
            return RedirectToAction("AccessDenied", "Home");
        }

        try
        {
            await _leaveRequestService.ApproveByManagerAsync(id, manager.Id, comments, cancellationToken);
            TempData["SuccessMessage"] = "Leave request approved and forwarded to HR.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(ManagerIndex));
    }

    [Authorize(Policy = PolicyNames.ManagerOnly)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ManagerReject(int id, string comments, CancellationToken cancellationToken)
    {
        var manager = await GetCurrentEmployeeAsync(cancellationToken);
        if (manager is null)
        {
            return RedirectToAction("AccessDenied", "Home");
        }

        try
        {
            await _leaveRequestService.RejectAsync(id, manager.Id, comments, cancellationToken);
            TempData["SuccessMessage"] = "Leave request rejected.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(ManagerIndex));
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpGet]
    public async Task<IActionResult> HrIndex(CancellationToken cancellationToken)
    {
        var pending = await _leaveRequestService.GetPendingForHRAsync(cancellationToken);

        return View(new HrLeaveViewModel
        {
            PendingRequests = pending.Select(r => MapReviewItem(r, includeManagerComments: true)).ToList(),
            SuccessMessage = TempData["SuccessMessage"] as string,
            ErrorMessage = TempData["ErrorMessage"] as string
        });
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HrApprove(int id, string? comments, CancellationToken cancellationToken)
    {
        var hrEmployee = await GetCurrentEmployeeAsync(cancellationToken);
        if (hrEmployee is null)
        {
            TempData["ErrorMessage"] = "An employee profile is required to finalize leave requests.";
            return RedirectToAction(nameof(HrIndex));
        }

        try
        {
            await _leaveRequestService.ApproveByHRAsync(id, hrEmployee.Id, comments, cancellationToken);
            TempData["SuccessMessage"] = "Leave request finalized. Employee balances updated.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(HrIndex));
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HrReject(int id, string comments, CancellationToken cancellationToken)
    {
        var hrEmployee = await GetCurrentEmployeeAsync(cancellationToken);
        if (hrEmployee is null)
        {
            TempData["ErrorMessage"] = "An employee profile is required to reject leave requests.";
            return RedirectToAction(nameof(HrIndex));
        }

        try
        {
            await _leaveRequestService.RejectAsync(id, hrEmployee.Id, comments, cancellationToken);
            TempData["SuccessMessage"] = "Leave request rejected.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(HrIndex));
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

    private static LeaveRequestItemViewModel MapLeaveItem(LeaveRequest request)
    {
        return new LeaveRequestItemViewModel
        {
            Id = request.Id,
            LeaveType = request.LeaveType.ToString(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            TotalDays = request.TotalDays,
            Reason = request.Reason,
            Status = FormatStatus(request.Status),
            SubmittedAt = request.SubmittedAt,
            ManagerComments = request.ManagerComments,
            HRComments = request.HRComments,
            CanCancel = request.Status == LeaveStatus.Pending
        };
    }

    private static LeaveReviewItemViewModel MapReviewItem(LeaveRequest request, bool includeManagerComments = false)
    {
        return new LeaveReviewItemViewModel
        {
            Id = request.Id,
            EmployeeName = request.Employee.FullName,
            EmployeeNumber = request.Employee.EmployeeNumber,
            DepartmentName = request.Employee.Department?.Name ?? "Unassigned",
            LeaveType = request.LeaveType.ToString(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            TotalDays = request.TotalDays,
            Reason = request.Reason,
            Status = FormatStatus(request.Status),
            SubmittedAt = request.SubmittedAt,
            ManagerComments = includeManagerComments ? request.ManagerComments : null
        };
    }

    private static string FormatStatus(LeaveStatus status) => status switch
    {
        LeaveStatus.Pending => "Pending Manager Review",
        LeaveStatus.ManagerApproved => "Pending HR Review",
        LeaveStatus.HRApproved => "Approved",
        LeaveStatus.Rejected => "Rejected",
        LeaveStatus.Cancelled => "Cancelled",
        _ => status.ToString()
    };

    private static IEnumerable<SelectListItem> BuildLeaveTypeOptions()
    {
        return Enum.GetValues<LeaveType>()
            .Select(t => new SelectListItem
            {
                Value = ((int)t).ToString(),
                Text = t switch
                {
                    LeaveType.Annual => "Annual Leave",
                    LeaveType.Sick => "Sick Leave",
                    LeaveType.ShortTermDeparture => "Short-Term Departure",
                    _ => t.ToString()
                }
            });
    }
}
