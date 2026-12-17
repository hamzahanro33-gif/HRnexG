using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRManagementSystem.Web.Models;

public class DepartmentListViewModel
{
    public IReadOnlyList<DepartmentListItemViewModel> Departments { get; set; } = [];
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}

public class DepartmentListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ManagerName { get; set; }
    public int EmployeeCount { get; set; }
    public bool IsActive { get; set; }
    public bool IsSystemDepartment { get; set; }
}

public class DepartmentFormViewModel
{
    public int? Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Department ID")]
    public string Code { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Please select a status.")]
    [Display(Name = "Status")]
    public string Status { get; set; } = string.Empty;

    [Display(Name = "Department Manager")]
    public int? ManagerId { get; set; }

    public IReadOnlyList<SelectListItem> ManagerOptions { get; set; } = [];
    public IReadOnlyList<SelectListItem> StatusOptions { get; set; } = [];
    public string? ErrorMessage { get; set; }
    public bool IsEdit => Id.HasValue;
    public bool CanEditCode => !IsEdit;
    public bool IsSystemDepartment { get; set; }
}

public class DepartmentDetailsViewModel
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ManagerName { get; set; }
    public string? ManagerSystemRole { get; set; }
    public string? ManagerEmail { get; set; }
    public int EmployeeCount { get; set; }
    public bool IsSystemDepartment { get; set; }
    public IReadOnlyList<DepartmentEmployeeRowViewModel> Employees { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class DepartmentEmployeeRowViewModel
{
    public string EmployeeNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public bool IsManager { get; set; }
    public string SystemRole { get; set; } = string.Empty;
}
