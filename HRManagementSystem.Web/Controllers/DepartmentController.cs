using HRManagementSystem.Domain.Constants;
using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Domain.Identity;
using HRManagementSystem.Service.Interfaces;
using HRManagementSystem.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRManagementSystem.Web.Controllers;

[Authorize(Policy = PolicyNames.HROrAdmin)]
public class DepartmentController : Controller
{
    private readonly IDepartmentService _departmentService;
    private readonly IEmployeeService _employeeService;
    private readonly UserManager<ApplicationUser> _userManager;

    public DepartmentController(
        IDepartmentService departmentService,
        IEmployeeService employeeService,
        UserManager<ApplicationUser> userManager)
    {
        _departmentService = departmentService;
        _employeeService = employeeService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var departments = await _departmentService.GetAllAsync(cancellationToken);

        var model = new DepartmentListViewModel
        {
            Departments = departments.Select(MapListItem).ToList(),
            SuccessMessage = TempData["SuccessMessage"] as string,
            ErrorMessage = TempData["ErrorMessage"] as string
        };

        return View(model);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View("Form", new DepartmentFormViewModel
        {
            StatusOptions = BuildStatusOptions()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DepartmentFormViewModel model, CancellationToken cancellationToken)
    {
        model.StatusOptions = BuildStatusOptions(model.Status);
        ValidateCreateFields(model, ModelState);

        if (!ModelState.IsValid)
        {
            model.ErrorMessage = "Please correct the highlighted fields and try again.";
            return View("Form", model);
        }

        if (!TryParseStatus(model.Status, out var isActive) || !isActive)
        {
            ModelState.AddModelError(nameof(model.Status), "New departments must be created as Active.");
            model.ErrorMessage = "Please correct the highlighted fields and try again.";
            return View("Form", model);
        }

        try
        {
            var department = await _departmentService.CreateAsync(
                model.Name,
                code: null,
                model.Description,
                cancellationToken);

            TempData["SuccessMessage"] =
                $"Department {department.Name} was created with ID {department.Code} and saved as Active.";
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            model.ErrorMessage = ex.Message;
            return View("Form", model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var department = await _departmentService.GetByIdAsync(id, cancellationToken);
        if (department is null)
        {
            return NotFound();
        }

        string? managerSystemRole = null;
        if (department.Manager is not null)
        {
            managerSystemRole = await GetEmployeeSystemRoleAsync(department.Manager, cancellationToken);
        }

        var employees = new List<DepartmentEmployeeRowViewModel>();
        foreach (var employee in department.Employees.OrderBy(e => e.LastName).ThenBy(e => e.FirstName))
        {
            employees.Add(new DepartmentEmployeeRowViewModel
            {
                EmployeeNumber = employee.EmployeeNumber,
                FullName = employee.FullName,
                Email = employee.Email,
                Status = ToStatus(employee.IsActive),
                IsManager = department.ManagerId == employee.Id,
                SystemRole = await GetEmployeeSystemRoleAsync(employee, cancellationToken)
            });
        }

        var model = new DepartmentDetailsViewModel
        {
            Id = department.Id,
            Code = department.Code,
            Name = department.Name,
            Description = department.Description,
            Status = ToStatus(department.IsActive),
            ManagerName = department.Manager?.FullName,
            ManagerSystemRole = managerSystemRole,
            ManagerEmail = department.Manager?.Email,
            EmployeeCount = department.Employees.Count,
            IsSystemDepartment = IsSystemDepartment(department.Code),
            CreatedAt = department.CreatedAt,
            UpdatedAt = department.UpdatedAt,
            Employees = employees
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var department = await _departmentService.GetByIdAsync(id, cancellationToken);
        if (department is null)
        {
            return NotFound();
        }

        var model = new DepartmentFormViewModel
        {
            Id = department.Id,
            Name = department.Name,
            Code = department.Code,
            Description = department.Description,
            Status = ToStatus(department.IsActive),
            ManagerId = department.ManagerId,
            IsSystemDepartment = IsSystemDepartment(department.Code),
            ManagerOptions = await BuildManagerOptionsAsync(department, cancellationToken),
            StatusOptions = BuildStatusOptions(ToStatus(department.IsActive))
        };

        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DepartmentFormViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;

        var department = await _departmentService.GetByIdAsync(id, cancellationToken);
        if (department is null)
        {
            return NotFound();
        }

        model.IsSystemDepartment = IsSystemDepartment(department.Code);
        model.Code = department.Code;
        model.ManagerOptions = await BuildManagerOptionsAsync(department, cancellationToken);
        model.StatusOptions = BuildStatusOptions(model.Status);

        ValidateEditFields(model, ModelState);

        if (!TryParseStatus(model.Status, out var isActive))
        {
            ModelState.AddModelError(nameof(model.Status), "Please select a status.");
        }

        if (!ModelState.IsValid)
        {
            model.ErrorMessage = "Please correct the highlighted fields and try again.";
            return View("Form", model);
        }

        var previousStatus = ToStatus(department.IsActive);
        var previousManagerId = department.ManagerId;
        var previousManagerName = department.Manager?.FullName;

        try
        {
            await _departmentService.UpdateAsync(id, model.Name, model.Description, isActive, cancellationToken);
            await _departmentService.AssignManagerAsync(id, model.ManagerId, cancellationToken);
            await SyncDepartmentManagerRolesAsync(previousManagerId, model.ManagerId, cancellationToken);

            string? newManagerName = null;
            if (model.ManagerId.HasValue)
            {
                var manager = await _employeeService.GetByIdAsync(model.ManagerId.Value, cancellationToken);
                newManagerName = manager?.FullName;
            }

            TempData["SuccessMessage"] = BuildEditSuccessMessage(
                previousStatus,
                model.Status,
                previousManagerId,
                model.ManagerId,
                previousManagerName,
                newManagerName);

            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            model.ErrorMessage = ex.Message;
            return View("Form", model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var department = await _departmentService.GetByIdAsync(id, cancellationToken);
        if (department is null)
        {
            return NotFound();
        }

        var previousManagerId = department.ManagerId;

        try
        {
            await _departmentService.DeleteAsync(id, cancellationToken);
            await SyncDepartmentManagerRolesAsync(previousManagerId, null, cancellationToken);

            TempData["SuccessMessage"] = $"Department {department.Name} ({department.Code}) was deleted.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task SyncDepartmentManagerRolesAsync(
        int? previousManagerEmployeeId,
        int? newManagerEmployeeId,
        CancellationToken cancellationToken)
    {
        if (previousManagerEmployeeId.HasValue
            && previousManagerEmployeeId != newManagerEmployeeId)
        {
            await SetEmployeeSystemRoleAsync(
                previousManagerEmployeeId.Value,
                RoleNames.Employee,
                cancellationToken);
        }

        if (newManagerEmployeeId.HasValue)
        {
            await SetEmployeeSystemRoleAsync(
                newManagerEmployeeId.Value,
                RoleNames.Manager,
                cancellationToken);
        }
    }

    private async Task SetEmployeeSystemRoleAsync(
        int employeeId,
        string role,
        CancellationToken cancellationToken)
    {
        var employee = await _employeeService.GetByIdAsync(employeeId, cancellationToken)
            ?? throw new InvalidOperationException("Employee not found.");

        var user = await _userManager.FindByIdAsync(employee.UserId)
            ?? throw new InvalidOperationException("Linked login account was not found.");

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Contains(RoleNames.Admin) || currentRoles.Contains(RoleNames.HR))
        {
            return;
        }

        if (currentRoles.Count == 1 && currentRoles[0] == role)
        {
            return;
        }

        if (currentRoles.Count > 0)
        {
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
        }

        await _userManager.AddToRoleAsync(user, role);
    }

    private async Task<string> GetEmployeeSystemRoleAsync(Employee employee, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(employee.UserId);
        if (user is null)
        {
            return "—";
        }

        var roles = await _userManager.GetRolesAsync(user);
        return ResolvePrimaryRole(roles);
    }

    private static DepartmentListItemViewModel MapListItem(Department department)
        => new()
        {
            Id = department.Id,
            Name = department.Name,
            Code = department.Code,
            Description = department.Description,
            ManagerName = department.Manager?.FullName,
            EmployeeCount = department.Employees.Count,
            IsActive = department.IsActive,
            IsSystemDepartment = IsSystemDepartment(department.Code)
        };

    private static bool IsSystemDepartment(string code)
        => code.Equals("HR", StringComparison.OrdinalIgnoreCase)
           || code.Equals("IT", StringComparison.OrdinalIgnoreCase);

    private async Task<IReadOnlyList<SelectListItem>> BuildManagerOptionsAsync(
        Department department,
        CancellationToken cancellationToken)
    {
        var employees = await _employeeService.GetAllAsync(cancellationToken);

        var options = new List<SelectListItem>
        {
            new("— No manager —", "", !department.ManagerId.HasValue)
        };

        foreach (var employee in employees
                     .Where(e => e.IsActive)
                     .OrderBy(e => e.LastName)
                     .ThenBy(e => e.FirstName))
        {
            var role = await GetEmployeeSystemRoleAsync(employee, cancellationToken);
            var departmentName = employee.Department?.Name ?? "—";
            var label = employee.DepartmentId == department.Id
                ? $"{employee.FullName} — {role}"
                : $"{employee.FullName} — {role} ({departmentName})";

            options.Add(new SelectListItem(
                label,
                employee.Id.ToString(),
                employee.Id == department.ManagerId));
        }

        return options;
    }

    private static void ValidateCreateFields(DepartmentFormViewModel model, ModelStateDictionary modelState)
    {
        modelState.Remove(nameof(model.Code));
        modelState.Remove(nameof(model.ManagerId));
        modelState.Remove(nameof(model.IsSystemDepartment));
    }

    private static void ValidateEditFields(DepartmentFormViewModel model, ModelStateDictionary modelState)
    {
        modelState.Remove(nameof(model.Code));
    }

    private static IReadOnlyList<SelectListItem> BuildStatusOptions(string? selected = null)
        =>
        [
            new("Select", "", string.IsNullOrEmpty(selected)),
            new("Active", "Active", selected == "Active"),
            new("Inactive", "Inactive", selected == "Inactive")
        ];

    private static bool TryParseStatus(string status, out bool isActive)
    {
        if (status == "Active")
        {
            isActive = true;
            return true;
        }

        if (status == "Inactive")
        {
            isActive = false;
            return true;
        }

        isActive = false;
        return false;
    }

    private static string ToStatus(bool isActive) => isActive ? "Active" : "Inactive";

    private static string ResolvePrimaryRole(IList<string> roles)
    {
        if (roles.Contains(RoleNames.Admin))
        {
            return RoleNames.Admin;
        }

        if (roles.Contains(RoleNames.HR))
        {
            return RoleNames.HR;
        }

        if (roles.Contains(RoleNames.Manager))
        {
            return RoleNames.Manager;
        }

        if (roles.Contains(RoleNames.Employee))
        {
            return RoleNames.Employee;
        }

        return roles.FirstOrDefault() ?? RoleNames.Employee;
    }

    private static string BuildEditSuccessMessage(
        string previousStatus,
        string newStatus,
        int? previousManagerId,
        int? newManagerId,
        string? previousManagerName,
        string? newManagerName)
    {
        var parts = new List<string> { "Saved department name and description." };

        if (!string.Equals(previousStatus, newStatus, StringComparison.Ordinal))
        {
            parts.Add(newStatus == "Active"
                ? "Status is now Active."
                : "Status is now Inactive and the department manager was cleared.");
        }

        if (previousManagerId != newManagerId)
        {
            if (newManagerId.HasValue)
            {
                parts.Add(
                    $"{newManagerName ?? "The selected employee"} is now department manager, moved into this department if needed, and their system role is {RoleNames.Manager}.");
            }
            else if (previousManagerId.HasValue)
            {
                parts.Add(
                    $"{previousManagerName ?? "The previous manager"} was removed as department manager and their system role is {RoleNames.Employee}, unless they are HR or Admin.");
            }
        }

        return string.Join(" ", parts);
    }
}
