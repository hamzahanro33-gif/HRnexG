using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRManagementSystem.Web.Models;

public class EmployeeListViewModel
{
    public IReadOnlyList<EmployeeListItemViewModel> Employees { get; set; } = [];
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}

public class EmployeeListItemViewModel
{
    public int Id { get; set; }
    public string EmployeeNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public decimal BaseSalary { get; set; }
    public bool IsActive { get; set; }
    public bool IsDepartmentManager { get; set; }
}

public class EmployeeFormViewModel
{
    public const string CompanyEmailDomain = "@company.com";

    public int? Id { get; set; }

    [Display(Name = "Employee ID")]
    public string EmployeeNumber { get; set; } = string.Empty;

    [Required]
    [Display(Name = "First Name")]
    [StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Last Name")]
    [StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Account Name")]
    [RegularExpression(@"^[a-zA-Z0-9._-]+$", ErrorMessage = "Use letters, numbers, dots, hyphens, or underscores only.")]
    [StringLength(64)]
    public string AccountName { get; set; } = string.Empty;

    [Display(Name = "Login Email")]
    public string Email { get; set; } = string.Empty;

    [Phone]
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }

    [Required]
    [Display(Name = "Hire Date")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    public DateOnly HireDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Range(1, int.MaxValue, ErrorMessage = "Please select a department.")]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [Range(0, double.MaxValue)]
    [Display(Name = "Base Salary")]
    public decimal BaseSalary { get; set; }

    [Range(0, 365)]
    [Display(Name = "Annual Leave Balance")]
    public decimal AnnualLeaveBalance { get; set; } = 21m;

    [Range(0, 365)]
    [Display(Name = "Sick Leave Balance")]
    public decimal SickLeaveBalance { get; set; } = 10m;

    [Required(ErrorMessage = "Please select a status.")]
    [Display(Name = "Status")]
    public string Status { get; set; } = string.Empty;

    [Display(Name = "System Role")]
    public string Role { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Initial Password")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Display(Name = "New Password")]
    public string? NewPassword { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = "Confirm New Password")]
    public string? ConfirmNewPassword { get; set; }

    [Display(Name = "Change login password")]
    public bool ChangePassword { get; set; }

    public IReadOnlyList<SelectListItem> DepartmentOptions { get; set; } = [];
    public IReadOnlyList<SelectListItem> RoleOptions { get; set; } = [];
    public IReadOnlyList<SelectListItem> StatusOptions { get; set; } = [];
    public string? ErrorMessage { get; set; }
    public bool IsEdit => Id.HasValue;

    public string FullEmailAddress =>
        string.IsNullOrWhiteSpace(AccountName)
            ? CompanyEmailDomain
            : $"{AccountName.Trim().ToLowerInvariant()}{CompanyEmailDomain}";
}

public class EmployeeProfileViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string EmployeeNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public DateOnly HireDate { get; set; }
    public decimal BaseSalary { get; set; }
    public decimal AnnualLeaveBalance { get; set; }
    public decimal SickLeaveBalance { get; set; }
    public bool IsActive { get; set; }
    public bool IsDepartmentManager { get; set; }
}

public class EmployeeDetailsViewModel
{
    public int Id { get; set; }
    public string EmployeeNumber { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string DepartmentCode { get; set; } = string.Empty;
    public DateOnly HireDate { get; set; }
    public decimal BaseSalary { get; set; }
    public decimal AnnualLeaveBalance { get; set; }
    public decimal SickLeaveBalance { get; set; }
    public bool IsActive { get; set; }
    public string SystemRole { get; set; } = string.Empty;
    public bool IsDepartmentManager { get; set; }
    public string? ManagedDepartmentName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class TeamOverviewViewModel
{
    public string DepartmentName { get; set; } = string.Empty;
    public IReadOnlyList<EmployeeListItemViewModel> TeamMembers { get; set; } = [];
    public string? ErrorMessage { get; set; }
}
