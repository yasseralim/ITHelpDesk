using System.Security.Claims;
using IThelp.Models.Identity;
using Microsoft.AspNetCore.Identity;

namespace IThelp.Middleware;

/// <summary>
/// Ensures deactivated accounts are immediately signed out even if they still hold a valid cookie.
/// </summary>
public class ActiveUserMiddleware
{
    private readonly RequestDelegate _next;

    public ActiveUserMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        if (context.User.Identity?.IsAuthenticated == true &&
            !context.Request.Path.StartsWithSegments("/account/login") &&
            !context.Request.Path.StartsWithSegments("/_framework") &&
            !context.Request.Path.StartsWithSegments("/_content"))
        {
            var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!string.IsNullOrEmpty(userId))
            {
                var user = await userManager.FindByIdAsync(userId);
                if (user is null || !user.IsActive)
                {
                    await signInManager.SignOutAsync();
                    context.Response.Redirect("/account/login?reason=inactive");
                    return;
                }
            }
        }

        await _next(context);
    }
}
