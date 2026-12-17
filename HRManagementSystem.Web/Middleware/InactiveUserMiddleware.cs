using HRManagementSystem.Domain.Identity;
using HRManagementSystem.Repository.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HRManagementSystem.Web.Middleware;

public class InactiveUserMiddleware
{
    private readonly RequestDelegate _next;

    public InactiveUserMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext dbContext)
    {
        // Accounts are provisioned by authorized administrators; public self-registration is disabled.
        if (context.Request.Path.StartsWithSegments("/Identity/Account/Register", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        if (context.User.Identity?.IsAuthenticated == true)
        {
            var user = await userManager.GetUserAsync(context.User);
            var isInactive = user is null or { IsActive: false };

            if (!isInactive && user is not null)
            {
                var employee = await dbContext.Employees
                    .AsNoTracking()
                    .FirstOrDefaultAsync(e => e.UserId == user.Id);

                isInactive = employee is { IsActive: false };
            }

            if (isInactive)
            {
                await signInManager.SignOutAsync();
                context.Response.Redirect("/Identity/Account/Login?deactivated=1");
                return;
            }
        }

        await _next(context);
    }
}
