using HRManagementSystem.Domain.Common;
using HRManagementSystem.Domain.Identity;

namespace HRManagementSystem.Domain.Entities;

public class Employee : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public string EmployeeNumber { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }

    public DateOnly HireDate { get; set; }
    public bool IsActive { get; set; } = true;

    public decimal BaseSalary { get; set; }
    public decimal AnnualLeaveBalance { get; set; }
    public decimal SickLeaveBalance { get; set; }

    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    public Department? ManagedDepartment { get; set; }

    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = [];
    public ICollection<Timecard> Timecards { get; set; } = [];
    public ICollection<PayrollRecord> PayrollRecords { get; set; } = [];
    public ICollection<LeaveRequest> LeaveRequests { get; set; } = [];

    public string FullName => $"{FirstName} {LastName}".Trim();
}
