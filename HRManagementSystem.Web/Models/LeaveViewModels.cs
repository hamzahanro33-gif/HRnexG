using System.ComponentModel.DataAnnotations;
using HRManagementSystem.Domain.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRManagementSystem.Web.Models;

public class SubmitLeaveFormViewModel
{
    [Required]
    [Display(Name = "Leave Type")]
    public LeaveType LeaveType { get; set; }

    [Required]
    [Display(Name = "Start Date")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required]
    [Display(Name = "End Date")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    public DateOnly EndDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required]
    [StringLength(1000, MinimumLength = 5)]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = string.Empty;
}

public class LeaveRequestItemViewModel
{
    public int Id { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal TotalDays { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public string? ManagerComments { get; set; }
    public string? HRComments { get; set; }
    public bool CanCancel { get; set; }
}

public class EmployeeLeaveViewModel
{
    public string EmployeeName { get; set; } = string.Empty;
    public decimal AnnualLeaveBalance { get; set; }
    public decimal SickLeaveBalance { get; set; }
    public SubmitLeaveFormViewModel SubmitForm { get; set; } = new();
    public IReadOnlyList<LeaveRequestItemViewModel> Requests { get; set; } = [];
    public IEnumerable<SelectListItem> LeaveTypeOptions { get; set; } = [];
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}

public class LeaveReviewItemViewModel
{
    public int Id { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeNumber { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string LeaveType { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal TotalDays { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public string? ManagerComments { get; set; }
    public string ReviewComments { get; set; } = string.Empty;
}

public class ManagerLeaveViewModel
{
    public string ManagerName { get; set; } = string.Empty;
    public IReadOnlyList<LeaveReviewItemViewModel> PendingRequests { get; set; } = [];
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}

public class HrLeaveViewModel
{
    public IReadOnlyList<LeaveReviewItemViewModel> PendingRequests { get; set; } = [];
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}
