using System.Security.Claims;
using HRManagementSystem.Domain.Constants;
using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Domain.Identity;
using HRManagementSystem.Service.Interfaces;
using HRManagementSystem.Web.Models;
using HRManagementSystem.Repository.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRManagementSystem.Web.Controllers;

[Authorize]
public class EmployeeController : Controller
{
    private readonly IEmployeeService _employeeService;
    private readonly IDepartmentService _departmentService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _dbContext;

    public EmployeeController(
        IEmployeeService employeeService,
        IDepartmentService departmentService,
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext dbContext)
    {
        _employeeService = employeeService;
        _departmentService = departmentService;
        _userManager = userManager;
        _dbContext = dbContext;
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var employees = await _employeeService.GetAllAsync(cancellationToken);
        var departments = await _departmentService.GetAllAsync(cancellationToken);
        var managerIds = departments
            .Where(d => d.ManagerId.HasValue)
            .Select(d => d.ManagerId!.Value)
            .ToHashSet();

        var model = new EmployeeListViewModel
        {
            Employees = employees.Select(e => MapListItem(e, managerIds.Contains(e.Id))).ToList(),
            SuccessMessage = TempData["SuccessMessage"] as string,
            ErrorMessage = TempData["ErrorMessage"] as string
        };

        return View(model);
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new EmployeeFormViewModel
        {
            DepartmentOptions = await BuildDepartmentOptionsAsync(cancellationToken, includePlaceholder: true),
            RoleOptions = BuildRoleOptions(),
            StatusOptions = BuildStatusOptions()
        };

        return View("Form", model);
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EmployeeFormViewModel model, CancellationToken cancellationToken)
    {
        NormalizeFormModel(model);
        model.DepartmentOptions = await BuildDepartmentOptionsAsync(cancellationToken, includePlaceholder: true);
        model.RoleOptions = BuildRoleOptions(model.Role);
        model.StatusOptions = BuildStatusOptions(model.Status);

        ValidateCreateFields(model, ModelState);

        if (!ModelState.IsValid)
        {
            model.ErrorMessage = "Please correct the highlighted fields and try again.";
            return View("Form", model);
        }

        if (!TryParseStatus(model.Status, out var isActive))
        {
            ModelState.AddModelError(nameof(model.Status), "Please select a status.");
            model.ErrorMessage = "Please correct the highlighted fields and try again.";
            return View("Form", model);
        }

        var email = BuildCompanyEmail(model.AccountName);

        var existingUser = await _userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            ModelState.AddModelError(nameof(model.AccountName), "An account with this name already exists.");
            model.ErrorMessage = "Please correct the highlighted fields and try again.";
            return View("Form", model);
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            IsActive = isActive
        };

        var createResult = await _userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            model.ErrorMessage = "Could not create the user account.";
            return View("Form", model);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, model.Role);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            foreach (var error in roleResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            model.ErrorMessage = "Could not assign the selected role.";
            return View("Form", model);
        }

        try
        {
            var employee = await _employeeService.CreateAsync(
                user.Id,
                employeeNumber: null,
                model.FirstName,
                model.LastName,
                email,
                model.PhoneNumber,
                model.HireDate,
                model.DepartmentId,
                model.BaseSalary,
                model.AnnualLeaveBalance,
                model.SickLeaveBalance,
                isActive,
                cancellationToken);

            TempData["SuccessMessage"] = isActive
                ? $"Employee {model.FirstName} {model.LastName} was created with ID {employee.EmployeeNumber}. Login email: {email}"
                : $"Employee {model.FirstName} {model.LastName} was created with ID {employee.EmployeeNumber}, but status is Inactive so they cannot sign in yet.";
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            await _userManager.DeleteAsync(user);
            model.ErrorMessage = ex.Message;
            return View("Form", model);
        }
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var employee = await _employeeService.GetByIdAsync(id, cancellationToken);
        if (employee is null)
        {
            return NotFound();
        }

        var allowAdmin = User.IsInRole(RoleNames.Admin);
        var user = await _userManager.FindByIdAsync(employee.UserId);
        var roles = user is not null ? await _userManager.GetRolesAsync(user) : [];
        var role = ResolvePrimaryRole(roles);

        var model = new EmployeeFormViewModel
        {
            Id = employee.Id,
            EmployeeNumber = employee.EmployeeNumber,
            FirstName = employee.FirstName,
            LastName = employee.LastName,
            AccountName = ExtractAccountName(employee.Email),
            Email = employee.Email,
            PhoneNumber = employee.PhoneNumber,
            HireDate = employee.HireDate,
            DepartmentId = employee.DepartmentId,
            BaseSalary = employee.BaseSalary,
            AnnualLeaveBalance = employee.AnnualLeaveBalance,
            SickLeaveBalance = employee.SickLeaveBalance,
            Status = ToStatus(employee.IsActive),
            Role = role,
            DepartmentOptions = await BuildDepartmentOptionsAsync(
                cancellationToken,
                currentDepartmentId: employee.DepartmentId),
            RoleOptions = BuildRoleOptions(role, allowAdmin),
            StatusOptions = BuildStatusOptions(ToStatus(employee.IsActive))
        };

        return View("Form", model);
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EmployeeFormViewModel model, CancellationToken cancellationToken)
    {
        model.Id = id;
        var allowAdmin = User.IsInRole(RoleNames.Admin);
        NormalizeFormModel(model);
        model.DepartmentOptions = await BuildDepartmentOptionsAsync(
            cancellationToken,
            currentDepartmentId: model.DepartmentId);
        model.RoleOptions = BuildRoleOptions(model.Role, allowAdmin);
        model.StatusOptions = BuildStatusOptions(model.Status);

        ValidateEditFields(model, ModelState, allowAdmin);

        if (!TryParseStatus(model.Status, out var isActive))
        {
            ModelState.AddModelError(nameof(model.Status), "Please select a status.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateEditReadOnlyFieldsAsync(id, model, cancellationToken);
            model.ErrorMessage = "Please correct the highlighted fields and try again.";
            return View("Form", model);
        }

        try
        {
            var employee = await _employeeService.GetByIdAsync(id, cancellationToken)
                ?? throw new InvalidOperationException("Employee not found.");

            var user = await _userManager.FindByIdAsync(employee.UserId);
            var previousRole = user is not null
                ? ResolvePrimaryRole(await _userManager.GetRolesAsync(user))
                : model.Role;
            var wasActive = employee.IsActive;

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            await _employeeService.UpdateAsync(
                id,
                model.FirstName,
                model.LastName,
                model.PhoneNumber,
                model.DepartmentId,
                model.BaseSalary,
                model.AnnualLeaveBalance,
                model.SickLeaveBalance,
                isActive,
                cancellationToken);

            await SyncUserAccountAsync(
                employee.UserId,
                isActive,
                model.Role,
                model.ChangePassword ? model.NewPassword : null,
                allowAdmin);
            await transaction.CommitAsync(cancellationToken);

            TempData["SuccessMessage"] = BuildEditSuccessMessage(
                wasActive,
                isActive,
                previousRole,
                model.Role,
                model.ChangePassword);
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            await PopulateEditReadOnlyFieldsAsync(id, model, cancellationToken);
            model.ErrorMessage = ex.Message;
            return View("Form", model);
        }
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var employee = await _employeeService.GetByIdAsync(id, cancellationToken);
        if (employee is null)
        {
            return NotFound();
        }

        var departments = await _departmentService.GetAllAsync(cancellationToken);
        var managedDepartment = departments.FirstOrDefault(d => d.ManagerId == employee.Id);

        var user = await _userManager.FindByIdAsync(employee.UserId);
        var roles = user is not null ? await _userManager.GetRolesAsync(user) : [];
        var systemRole = roles.Count > 0 ? ResolvePrimaryRole(roles) : "—";

        var model = new EmployeeDetailsViewModel
        {
            Id = employee.Id,
            EmployeeNumber = employee.EmployeeNumber,
            FirstName = employee.FirstName,
            LastName = employee.LastName,
            FullName = employee.FullName,
            Email = employee.Email,
            PhoneNumber = employee.PhoneNumber,
            DepartmentName = employee.Department?.Name ?? "—",
            DepartmentCode = employee.Department?.Code ?? "—",
            HireDate = employee.HireDate,
            BaseSalary = employee.BaseSalary,
            AnnualLeaveBalance = employee.AnnualLeaveBalance,
            SickLeaveBalance = employee.SickLeaveBalance,
            IsActive = employee.IsActive,
            SystemRole = systemRole,
            IsDepartmentManager = managedDepartment is not null,
            ManagedDepartmentName = managedDepartment?.Name,
            CreatedAt = employee.CreatedAt,
            UpdatedAt = employee.UpdatedAt
        };

        return View(model);
    }

    [Authorize(Policy = PolicyNames.HROrAdmin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        var employee = await _employeeService.GetByIdAsync(id, cancellationToken);
        if (employee is null)
        {
            return NotFound();
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrWhiteSpace(currentUserId) && employee.UserId == currentUserId)
        {
            TempData["ErrorMessage"] = "You cannot deactivate your own employee account while signed in.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            var user = await _userManager.FindByIdAsync(employee.UserId);
            if (user is not null)
            {
                user.IsActive = false;
                var updateResult = await _userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        string.Join(", ", updateResult.Errors.Select(e => e.Description)));
                }
                await _userManager.UpdateSecurityStampAsync(user);
            }

            await _employeeService.SetActiveAsync(id, false, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            TempData["SuccessMessage"] = $"Employee {employee.FullName} was deactivated. Their records were kept.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = PolicyNames.EmployeeOnly)]
    [HttpGet]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken)
    {
        var employee = await GetCurrentEmployeeAsync(cancellationToken);
        if (employee is null)
        {
            return RedirectToAction("AccessDenied", "Home");
        }

        var departments = await _departmentService.GetAllAsync(cancellationToken);
        var isManager = departments.Any(d => d.ManagerId == employee.Id);

        var model = new EmployeeProfileViewModel
        {
            FullName = employee.FullName,
            EmployeeNumber = employee.EmployeeNumber,
            Email = employee.Email,
            PhoneNumber = employee.PhoneNumber,
            DepartmentName = employee.Department?.Name ?? "—",
            HireDate = employee.HireDate,
            BaseSalary = employee.BaseSalary,
            AnnualLeaveBalance = employee.AnnualLeaveBalance,
            SickLeaveBalance = employee.SickLeaveBalance,
            IsActive = employee.IsActive,
            IsDepartmentManager = isManager
        };

        return View(model);
    }

    [Authorize(Policy = PolicyNames.ManagerOnly)]
    [HttpGet]
    public async Task<IActionResult> Team(CancellationToken cancellationToken)
    {
        var manager = await GetCurrentEmployeeAsync(cancellationToken);
        if (manager is null)
        {
            return RedirectToAction("AccessDenied", "Home");
        }

        var departments = await _departmentService.GetAllAsync(cancellationToken);
        var managedDepartment = departments.FirstOrDefault(d => d.ManagerId == manager.Id);
        if (managedDepartment is null)
        {
            return View(new TeamOverviewViewModel
            {
                ErrorMessage = "You are not assigned as a department manager."
            });
        }

        var team = await _employeeService.GetByDepartmentIdAsync(managedDepartment.Id, cancellationToken);

        return View(new TeamOverviewViewModel
        {
            DepartmentName = managedDepartment.Name,
            TeamMembers = team.Select(e => MapListItem(e, e.Id == manager.Id)).ToList()
        });
    }

    private async Task PopulateEditReadOnlyFieldsAsync(
        int id,
        EmployeeFormViewModel model,
        CancellationToken cancellationToken)
    {
        var employee = await _employeeService.GetByIdAsync(id, cancellationToken);
        if (employee is null)
        {
            return;
        }

        model.EmployeeNumber = employee.EmployeeNumber;
        model.AccountName = ExtractAccountName(employee.Email);
        model.Email = employee.Email;
        model.HireDate = employee.HireDate;

        var user = await _userManager.FindByIdAsync(employee.UserId);
        if (user is not null)
        {
            var roles = await _userManager.GetRolesAsync(user);
            model.Role = ResolvePrimaryRole(roles);
            model.RoleOptions = BuildRoleOptions(model.Role, User.IsInRole(RoleNames.Admin));
        }
    }

    private async Task SyncUserAccountAsync(
        string userId,
        bool isActive,
        string? role = null,
        string? newPassword = null,
        bool allowAdmin = false)
    {
        var user = await _userManager.FindByIdAsync(userId)
            ?? throw new InvalidOperationException("Linked login account was not found.");

        user.IsActive = isActive;
        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join(", ", updateResult.Errors.Select(e => e.Description)));
        }

        if (!string.IsNullOrWhiteSpace(role) && IsAllowedRole(role, allowAdmin))
        {
            var currentRoles = await _userManager.GetRolesAsync(user);
            if (currentRoles.Count > 0)
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
                if (!removeResult.Succeeded)
                    throw new InvalidOperationException(string.Join(", ", removeResult.Errors.Select(e => e.Description)));
            }

            var addResult = await _userManager.AddToRoleAsync(user, role);
            if (!addResult.Succeeded)
                throw new InvalidOperationException(string.Join(", ", addResult.Errors.Select(e => e.Description)));
            await _userManager.UpdateSecurityStampAsync(user);
        }

        if (!string.IsNullOrWhiteSpace(newPassword))
        {
            var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
            var resetResult = await _userManager.ResetPasswordAsync(user, resetToken, newPassword);
            if (!resetResult.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(", ", resetResult.Errors.Select(e => e.Description)));
            }
        }
    }

    private static void NormalizeFormModel(EmployeeFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.PhoneNumber))
        {
            model.PhoneNumber = null;
        }

        model.AccountName = NormalizeAccountName(model.AccountName);
    }

    private static void ValidateCreateFields(EmployeeFormViewModel model, ModelStateDictionary modelState)
    {
        modelState.Remove(nameof(model.EmployeeNumber));
        modelState.Remove(nameof(model.Email));
        modelState.Remove(nameof(model.NewPassword));
        modelState.Remove(nameof(model.ConfirmNewPassword));

        if (string.IsNullOrWhiteSpace(model.AccountName))
        {
            modelState.AddModelError(nameof(model.AccountName), "Account name is required.");
        }

        if (!IsAllowedRole(model.Role))
        {
            modelState.AddModelError(nameof(model.Role), "Please select a system role.");
        }

        if (string.IsNullOrWhiteSpace(model.Password))
        {
            modelState.AddModelError(nameof(model.Password), "Initial password is required.");
        }
        else if (model.Password.Length < 12)
        {
            modelState.AddModelError(nameof(model.Password), "Password must be at least 12 characters.");
        }

        if (model.Password != model.ConfirmPassword)
        {
            modelState.AddModelError(nameof(model.ConfirmPassword), "Passwords do not match.");
        }
    }

    private static void ValidateEditFields(
        EmployeeFormViewModel model,
        ModelStateDictionary modelState,
        bool allowAdmin)
    {
        modelState.Remove(nameof(model.Password));
        modelState.Remove(nameof(model.ConfirmPassword));
        modelState.Remove(nameof(model.AccountName));
        modelState.Remove(nameof(model.Email));
        modelState.Remove(nameof(model.EmployeeNumber));
        modelState.Remove(nameof(model.HireDate));

        if (!IsAllowedRole(model.Role, allowAdmin))
        {
            modelState.AddModelError(nameof(model.Role), "Please select a system role.");
        }

        if (!model.ChangePassword)
        {
            modelState.Remove(nameof(model.NewPassword));
            modelState.Remove(nameof(model.ConfirmNewPassword));
            model.NewPassword = null;
            model.ConfirmNewPassword = null;
            return;
        }

        if (string.IsNullOrWhiteSpace(model.NewPassword) || model.NewPassword.Length < 12)
        {
            modelState.AddModelError(nameof(model.NewPassword), "New password must be at least 12 characters.");
        }

        if (model.NewPassword != model.ConfirmNewPassword)
        {
            modelState.AddModelError(nameof(model.ConfirmNewPassword), "Passwords do not match.");
        }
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

    private async Task<IReadOnlyList<SelectListItem>> BuildDepartmentOptionsAsync(
        CancellationToken cancellationToken,
        bool includePlaceholder = false,
        int? currentDepartmentId = null)
    {
        var departments = await _departmentService.GetAllAsync(cancellationToken);
        var options = new List<SelectListItem>();

        if (includePlaceholder)
        {
            options.Add(new SelectListItem("Select", "", !currentDepartmentId.HasValue || currentDepartmentId == 0));
        }

        options.AddRange(departments
            .Where(d => d.IsActive || d.Id == currentDepartmentId)
            .OrderBy(d => d.Name)
            .Select(d => new SelectListItem(
                d.IsActive ? d.Name : $"{d.Name} (Inactive)",
                d.Id.ToString(),
                d.Id == currentDepartmentId)));

        return options;
    }

    private static IReadOnlyList<SelectListItem> BuildRoleOptions(string? selected = null, bool includeAdmin = false)
    {
        var options = new List<SelectListItem>
        {
            new("Select", "", string.IsNullOrEmpty(selected))
        };

        if (includeAdmin)
        {
            options.Add(new(RoleNames.Admin, RoleNames.Admin, selected == RoleNames.Admin));
        }

        options.Add(new(RoleNames.Employee, RoleNames.Employee, selected == RoleNames.Employee));
        options.Add(new(RoleNames.Manager, RoleNames.Manager, selected == RoleNames.Manager));
        options.Add(new(RoleNames.HR, RoleNames.HR, selected == RoleNames.HR));

        return options;
    }

    private static IReadOnlyList<SelectListItem> BuildStatusOptions(string? selected = null)
        =>
        [
            new("Select", "", string.IsNullOrEmpty(selected)),
            new("Active", "Active", selected == "Active"),
            new("Inactive", "Inactive", selected == "Inactive")
        ];

    private static bool IsAllowedRole(string role, bool allowAdmin = false)
        => role is RoleNames.Employee or RoleNames.Manager or RoleNames.HR
           || (allowAdmin && role == RoleNames.Admin);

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
        bool wasActive,
        bool isActive,
        string previousRole,
        string newRole,
        bool passwordChanged)
    {
        var parts = new List<string>
        {
            "Saved name, phone, department, salary, and leave balances."
        };

        if (wasActive != isActive)
        {
            parts.Add(isActive
                ? "Status is now Active and the employee can sign in."
                : "Status is now Inactive and the employee cannot sign in.");
        }

        if (!string.Equals(previousRole, newRole, StringComparison.Ordinal))
        {
            parts.Add($"System role is now {newRole}.");
        }

        if (passwordChanged)
        {
            parts.Add("Login password was updated.");
        }

        return string.Join(" ", parts);
    }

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

    private static string BuildCompanyEmail(string accountName)
        => $"{NormalizeAccountName(accountName)}{EmployeeFormViewModel.CompanyEmailDomain}";

    private static string NormalizeAccountName(string accountName)
    {
        var name = accountName.Trim().ToLowerInvariant();

        if (name.EndsWith(EmployeeFormViewModel.CompanyEmailDomain, StringComparison.OrdinalIgnoreCase))
        {
            name = name[..^EmployeeFormViewModel.CompanyEmailDomain.Length];
        }

        if (name.Contains('@'))
        {
            name = name.Split('@')[0];
        }

        return name.Trim();
    }

    private static string ExtractAccountName(string email)
    {
        var atIndex = email.IndexOf('@');
        return atIndex > 0 ? email[..atIndex] : email;
    }

    private static EmployeeListItemViewModel MapListItem(Employee employee, bool isDepartmentManager)
        => new()
        {
            Id = employee.Id,
            EmployeeNumber = employee.EmployeeNumber,
            FullName = employee.FullName,
            Email = employee.Email,
            DepartmentName = employee.Department?.Name ?? "—",
            BaseSalary = employee.BaseSalary,
            IsActive = employee.IsActive,
            IsDepartmentManager = isDepartmentManager
        };
}
