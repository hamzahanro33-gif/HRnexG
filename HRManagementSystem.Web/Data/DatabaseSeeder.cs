using HRManagementSystem.Domain.Constants;
using HRManagementSystem.Domain.Entities;
using HRManagementSystem.Domain.Identity;
using HRManagementSystem.Repository.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HRManagementSystem.Web.Data;

public static class DatabaseSeeder
{
    private sealed record SeedAccount(
        string Email,
        string? Password,
        string Role,
        string EmployeeNumber,
        string FirstName,
        string LastName,
        string DepartmentCode,
        decimal BaseSalary,
        bool IsDepartmentManager);

    public static async Task SeedAsync(IServiceProvider serviceProvider, IConfiguration configuration)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await SeedRolesAsync(roleManager);

        var departments = await SeedDepartmentsAsync(context);
        var accounts = GetSeedAccounts(configuration);
        var employeesByEmail = new Dictionary<string, Employee>();
        var managerProfileCreated = false;

        foreach (var account in accounts)
        {
            var department = departments[account.DepartmentCode];
            var existingUser = await userManager.FindByEmailAsync(account.Email);

            if (existingUser is null)
            {
                if (string.IsNullOrWhiteSpace(account.Password))
                {
                    throw new InvalidOperationException(
                        $"Set InitialUsers:{account.Role}:Password in user secrets or the deployment secret store before first launch.");
                }

                var user = new ApplicationUser
                {
                    UserName = account.Email,
                    Email = account.Email,
                    EmailConfirmed = true,
                    IsActive = true
                };

                var result = await userManager.CreateAsync(user, account.Password);
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Failed to create user '{account.Email}': {errors}");
                }

                var roleResult = await userManager.AddToRoleAsync(user, account.Role);
                if (!roleResult.Succeeded)
                {
                    var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Failed to assign role '{account.Role}' to '{account.Email}': {errors}");
                }

                existingUser = user;
            }

            var existingEmployee = await context.Employees
                .FirstOrDefaultAsync(e => e.UserId == existingUser.Id);

            if (existingEmployee is null)
            {
                var emailMatch = await context.Employees.FirstOrDefaultAsync(e => e.Email == account.Email);
                if (emailMatch is not null)
                {
                    throw new InvalidOperationException(
                        $"Employee profile for '{account.Email}' is already linked to another user. Resolve the link manually; startup will not reassign it.");
                }

                existingEmployee = new Employee
                {
                    UserId = existingUser.Id,
                    EmployeeNumber = account.EmployeeNumber,
                    FirstName = account.FirstName,
                    LastName = account.LastName,
                    Email = account.Email,
                    HireDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-2)),
                    IsActive = true,
                    BaseSalary = account.BaseSalary,
                    AnnualLeaveBalance = 21m,
                    SickLeaveBalance = 10m,
                    DepartmentId = department.Id
                };

                context.Employees.Add(existingEmployee);
                managerProfileCreated |= account.IsDepartmentManager;
            }

            employeesByEmail[account.Email] = existingEmployee;
        }

        await context.SaveChangesAsync();

        var managerAccount = accounts.First(a => a.IsDepartmentManager);
        if (managerProfileCreated && employeesByEmail.TryGetValue(managerAccount.Email, out var managerEmployee))
        {
            var managedDepartment = departments[managerAccount.DepartmentCode];
            if (managedDepartment.ManagerId != managerEmployee.Id)
            {
                managedDepartment.ManagerId = managerEmployee.Id;
                managedDepartment.UpdatedAt = DateTime.UtcNow;
                await context.SaveChangesAsync();
            }
        }
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var roleName in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(roleName));
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"Failed to create role '{roleName}': {errors}");
                }
            }
        }
    }

    private static async Task<Dictionary<string, Department>> SeedDepartmentsAsync(ApplicationDbContext context)
    {
        var definitions = new[]
        {
            new { Code = "HR", Name = "Human Resources", Description = "Workforce planning, payroll, and employee lifecycle." },
            new { Code = "IT", Name = "Information Technology", Description = "Technology operations and internal systems support." }
        };

        var departments = new Dictionary<string, Department>();

        foreach (var definition in definitions)
        {
            var existing = await context.Departments
                .FirstOrDefaultAsync(d => d.Code == definition.Code);

            if (existing is not null)
            {
                departments[definition.Code] = existing;
                continue;
            }

            var department = new Department
            {
                Code = definition.Code,
                Name = definition.Name,
                Description = definition.Description,
                IsActive = true
            };

            context.Departments.Add(department);
            departments[definition.Code] = department;
        }

        await context.SaveChangesAsync();
        return departments;
    }

    private static IReadOnlyList<SeedAccount> GetSeedAccounts(IConfiguration configuration) =>
    [
        new("admin@company.com", configuration["InitialUsers:Admin:Password"], RoleNames.Admin, "EMP-001", "System", "Administrator", "HR", 100_000m, false),
        new("hr@company.com", configuration["InitialUsers:HR:Password"], RoleNames.HR, "EMP-002", "Sarah", "Hassan", "HR", 75_000m, false),
        new("manager@company.com", configuration["InitialUsers:Manager:Password"], RoleNames.Manager, "EMP-003", "Omar", "Khalil", "IT", 85_000m, true),
        new("employee@company.com", configuration["InitialUsers:Employee:Password"], RoleNames.Employee, "EMP-004", "Layla", "Ahmad", "IT", 50_000m, false)
    ];
}
