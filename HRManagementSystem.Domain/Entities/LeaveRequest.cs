using HRManagementSystem.Domain.Common;
using HRManagementSystem.Domain.Enums;

namespace HRManagementSystem.Domain.Entities;

public class LeaveRequest : BaseEntity
{
    public int EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;

    public LeaveType LeaveType { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal TotalDays { get; set; }
    public string Reason { get; set; } = string.Empty;

    public LeaveStatus Status { get; set; } = LeaveStatus.Pending;
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

    public int? ManagerReviewedById { get; set; }
    public Employee? ManagerReviewedBy { get; set; }
    public DateTime? ManagerReviewedAt { get; set; }
    public string? ManagerComments { get; set; }

    public int? HRReviewedById { get; set; }
    public Employee? HRReviewedBy { get; set; }
    public DateTime? HRReviewedAt { get; set; }
    public string? HRComments { get; set; }
}
