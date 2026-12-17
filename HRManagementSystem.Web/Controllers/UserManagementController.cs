using System.Security.Claims;
using HRManagementSystem.Domain.Constants;
using HRManagementSystem.Domain.Identity;
using HRManagementSystem.Service.Interfaces;
using HRManagementSystem.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRManagementSystem.Web.Controllers;

[Authorize(Policy = PolicyNames.AdminOnly)]
public class UserManagementController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmployeeService _employeeService;

    public UserManagementController(
        UserManager<ApplicationUser> userManager,
        IEmployeeService employeeService)
    {
        _userManager = userManager;
        _employeeService = employeeService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var users = await _userManager.Users
            .OrderBy(u => u.Email)
            .ToListAsync(cancellationToken);

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var rows = new List<UserAccountListItemViewModel>();

        foreach (var user in users)
        {
            rows.Add(await MapListItemAsync(user, currentUserId, cancellationToken));
        }

        var model = new UserManagementIndexViewModel
        {
            Users = rows,
            TotalUsers = rows.Count,
            ActiveUsers = rows.Count(u => u.IsActive),
            InactiveUsers = rows.Count(u => !u.IsActive),
            UsersWithoutEmployeeProfile = rows.Count(u => !u.HasEmployeeProfile),
            SuccessMessage = TempData["SuccessMessage"] as string,
            ErrorMessage = TempData["ErrorMessage"] as string
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(string id, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var model = await MapDetailsAsync(user, cancellationToken);
        model.SuccessMessage = TempData["SuccessMessage"] as string;
        model.ErrorMessage = TempData["ErrorMessage"] as string;
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var model = await MapEditAsync(user, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UserAccountEditViewModel model, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByIdAsync(model.UserId);
        if (user is null)
        {
            return NotFound();
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        model.IsCurrentUser = user.Id == currentUserId;
        model.Email = user.Email ?? string.Empty;
        model.RoleOptions = BuildRoleOptions(model.Role);
        model.StatusOptions = BuildStatusOptions(model.Status);
        model.HasEmployeeProfile = await _employeeService.GetByUserIdAsync(user.Id, cancellationToken) is not null;

        ValidateEdit(model);

        if (!ModelState.IsValid)
        {
            var employee = await _employeeService.GetByUserIdAsync(user.Id, cancellationToken);
            model.EmployeeId = employee?.Id;
            model.EmployeeName = employee?.FullName;
            model.ErrorMessage = "Please correct the highlighted fields and try again.";
            return View(model);
        }

        var isActive = model.Status == "Active";
        if (model.IsCurrentUser && !isActive)
        {
            ModelState.AddModelError(nameof(model.Status), "You cannot deactivate your own account.");
            model.ErrorMessage = "Please correct the highlighted fields and try again.";
            return View(model);
        }

        if (model.IsCurrentUser && model.Role != RoleNames.Admin)
        {
            ModelState.AddModelError(nameof(model.Role), "You cannot remove the Admin role from your own account.");
            model.ErrorMessage = "Please correct the highlighted fields and try again.";
            return View(model);
        }

        try
        {
            var previousRole = ResolvePrimaryRole(await _userManager.GetRolesAsync(user));
            var wasActive = user.IsActive;

            user.IsActive = isActive;
            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                throw new InvalidOperationException(string.Join(", ", updateResult.Errors.Select(e => e.Description)));
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            if (currentRoles.Count > 0)
            {
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
            }

            await _userManager.AddToRoleAsync(user, model.Role);

            if (model.ChangePassword)
            {
                var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
                var resetResult = await _userManager.ResetPasswordAsync(user, resetToken, model.NewPassword!);
                if (!resetResult.Succeeded)
                {
                    throw new InvalidOperationException(string.Join(", ", resetResult.Errors.Select(e => e.Description)));
                }
            }

            var linkedEmployee = await _employeeService.GetByUserIdAsync(user.Id, cancellationToken);
            if (linkedEmployee is not null && linkedEmployee.IsActive != isActive)
            {
                await _employeeService.UpdateAsync(
                    linkedEmployee.Id,
                    linkedEmployee.FirstName,
                    linkedEmployee.LastName,
                    linkedEmployee.PhoneNumber,
                    linkedEmployee.DepartmentId,
                    linkedEmployee.BaseSalary,
                    linkedEmployee.AnnualLeaveBalance,
                    linkedEmployee.SickLeaveBalance,
                    isActive,
                    cancellationToken);
            }

            TempData["SuccessMessage"] = BuildSuccessMessage(wasActive, isActive, previousRole, model.Role, model.ChangePassword);
            return RedirectToAction(nameof(Details), new { id = user.Id });
        }
        catch (InvalidOperationException ex)
        {
            model.ErrorMessage = ex.Message;
            return View(model);
        }
    }

    private async Task<UserAccountListItemViewModel> MapListItemAsync(
        ApplicationUser user,
        string? currentUserId,
        CancellationToken cancellationToken)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var employee = await _employeeService.GetByUserIdAsync(user.Id, cancellationToken);

        return new UserAccountListItemViewModel
        {
            UserId = user.Id,
            Email = user.Email ?? "—",
            SystemRole = roles.Count > 0 ? ResolvePrimaryRole(roles) : "—",
            IsActive = user.IsActive,
            HasEmployeeProfile = employee is not null,
            EmployeeId = employee?.Id,
            EmployeeNumber = employee?.EmployeeNumber,
            EmployeeName = employee?.FullName,
            DepartmentName = employee?.Department?.Name,
            IsCurrentUser = user.Id == currentUserId
        };
    }

    private async Task<UserAccountDetailsViewModel> MapDetailsAsync(
        ApplicationUser user,
        CancellationToken cancellationToken)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var employee = await _employeeService.GetByUserIdAsync(user.Id, cancellationToken);
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return new UserAccountDetailsViewModel
        {
            UserId = user.Id,
            Email = user.Email ?? "—",
            SystemRole = roles.Count > 0 ? ResolvePrimaryRole(roles) : "—",
            IsActive = user.IsActive,
            HasEmployeeProfile = employee is not null,
            EmployeeId = employee?.Id,
            EmployeeNumber = employee?.EmployeeNumber,
            EmployeeName = employee?.FullName,
            DepartmentName = employee?.Department?.Name,
            IsCurrentUser = user.Id == currentUserId
        };
    }

    private async Task<UserAccountEditViewModel> MapEditAsync(
        ApplicationUser user,
        CancellationToken cancellationToken)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var employee = await _employeeService.GetByUserIdAsync(user.Id, cancellationToken);
        var role = roles.Count > 0 ? ResolvePrimaryRole(roles) : RoleNames.Employee;
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return new UserAccountEditViewModel
        {
            UserId = user.Id,
            Email = user.Email ?? "—",
            Role = role,
            Status = user.IsActive ? "Active" : "Inactive",
            HasEmployeeProfile = employee is not null,
            EmployeeId = employee?.Id,
            EmployeeName = employee?.FullName,
            IsCurrentUser = user.Id == currentUserId,
            RoleOptions = BuildRoleOptions(role),
            StatusOptions = BuildStatusOptions(user.IsActive ? "Active" : "Inactive")
        };
    }

    private void ValidateEdit(UserAccountEditViewModel model)
    {
        ModelState.Remove(nameof(model.NewPassword));
        ModelState.Remove(nameof(model.ConfirmNewPassword));

        if (!RoleNames.All.Contains(model.Role))
        {
            ModelState.AddModelError(nameof(model.Role), "Please select a valid system role.");
        }

        if (model.Status is not ("Active" or "Inactive"))
        {
            ModelState.AddModelError(nameof(model.Status), "Please select a status.");
        }

        if (!model.ChangePassword)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(model.NewPassword) || model.NewPassword.Length < 8)
        {
            ModelState.AddModelError(nameof(model.NewPassword), "New password must be at least 8 characters.");
        }

        if (model.NewPassword != model.ConfirmNewPassword)
        {
            ModelState.AddModelError(nameof(model.ConfirmNewPassword), "Passwords do not match.");
        }
    }

    private static IReadOnlyList<SelectListItem> BuildRoleOptions(string? selected = null)
        => RoleNames.All
            .Select(role => new SelectListItem(role, role, role == selected))
            .ToList();

    private static IReadOnlyList<SelectListItem> BuildStatusOptions(string? selected = null)
        =>
        [
            new("Active", "Active", selected == "Active"),
            new("Inactive", "Inactive", selected == "Inactive")
        ];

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

        return RoleNames.Employee;
    }

    private static string BuildSuccessMessage(
        bool wasActive,
        bool isActive,
        string previousRole,
        string newRole,
        bool passwordChanged)
    {
        var parts = new List<string> { "Account updated." };

        if (wasActive != isActive)
        {
            parts.Add(isActive ? "Account is now active." : "Account is now inactive.");
        }

        if (previousRole != newRole)
        {
            parts.Add($"System role changed from {previousRole} to {newRole}.");
        }

        if (passwordChanged)
        {
            parts.Add("Login password was reset.");
        }

        return string.Join(" ", parts);
    }
}
