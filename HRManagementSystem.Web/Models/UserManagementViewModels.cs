using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRManagementSystem.Web.Models;

public class UserManagementIndexViewModel
{
    public IReadOnlyList<UserAccountListItemViewModel> Users { get; set; } = [];
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int InactiveUsers { get; set; }
    public int UsersWithoutEmployeeProfile { get; set; }
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}

public class UserAccountListItemViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string SystemRole { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool HasEmployeeProfile { get; set; }
    public int? EmployeeId { get; set; }
    public string? EmployeeNumber { get; set; }
    public string? EmployeeName { get; set; }
    public string? DepartmentName { get; set; }
    public bool IsCurrentUser { get; set; }
}

public class UserAccountDetailsViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string SystemRole { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool HasEmployeeProfile { get; set; }
    public int? EmployeeId { get; set; }
    public string? EmployeeNumber { get; set; }
    public string? EmployeeName { get; set; }
    public string? DepartmentName { get; set; }
    public bool IsCurrentUser { get; set; }
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}

public class UserAccountEditViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public bool HasEmployeeProfile { get; set; }
    public int? EmployeeId { get; set; }
    public string? EmployeeName { get; set; }
    public bool IsCurrentUser { get; set; }
    public bool ChangePassword { get; set; }
    public string? NewPassword { get; set; }
    public string? ConfirmNewPassword { get; set; }
    public IReadOnlyList<SelectListItem> RoleOptions { get; set; } = [];
    public IReadOnlyList<SelectListItem> StatusOptions { get; set; } = [];
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}
