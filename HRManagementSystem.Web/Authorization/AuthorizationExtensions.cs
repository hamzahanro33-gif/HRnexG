using HRManagementSystem.Domain.Constants;
using Microsoft.AspNetCore.Authorization;

namespace HRManagementSystem.Web.Authorization;

public static class AuthorizationExtensions
{
    public static IServiceCollection AddHrmsAuthorizationPolicies(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(PolicyNames.AdminOnly, policy =>
                policy.RequireRole(RoleNames.Admin))
            .AddPolicy(PolicyNames.HROnly, policy =>
                policy.RequireRole(RoleNames.HR))
            .AddPolicy(PolicyNames.ManagerOnly, policy =>
                policy.RequireRole(RoleNames.Manager))
            .AddPolicy(PolicyNames.EmployeeOnly, policy =>
                policy.RequireRole(RoleNames.Employee))
            .AddPolicy(PolicyNames.HROrAdmin, policy =>
                policy.RequireRole(RoleNames.Admin, RoleNames.HR))
            .AddPolicy(PolicyNames.ManagerOrAbove, policy =>
                policy.RequireRole(RoleNames.Admin, RoleNames.HR, RoleNames.Manager));

        return services;
    }
}
