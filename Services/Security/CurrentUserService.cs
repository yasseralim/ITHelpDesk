using System.Security.Claims;
using IThelp.Models.Constants;
using Microsoft.AspNetCore.Components.Authorization;

namespace IThelp.Services.Security;

public interface ICurrentUserService
{
    Task<ClaimsPrincipal> GetPrincipalAsync();
    Task<string?> GetUserIdAsync();
    Task<string?> GetUserNameAsync();
    Task<bool> IsInRoleAsync(string role);
    Task<bool> IsSupportStaffAsync();
    Task<bool> IsSupervisorOrAdminAsync();
}

public class CurrentUserService : ICurrentUserService
{
    private readonly AuthenticationStateProvider _authStateProvider;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(
        AuthenticationStateProvider authStateProvider,
        IHttpContextAccessor httpContextAccessor)
    {
        _authStateProvider = authStateProvider;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<ClaimsPrincipal> GetPrincipalAsync()
    {
        try
        {
            var state = await _authStateProvider.GetAuthenticationStateAsync();
            if (state.User.Identity?.IsAuthenticated == true)
            {
                return state.User;
            }
        }
        catch (InvalidOperationException)
        {
            // Outside Blazor circuit (e.g. HTTP download endpoint)
        }

        return _httpContextAccessor.HttpContext?.User ?? new ClaimsPrincipal(new ClaimsIdentity());
    }

    public async Task<string?> GetUserIdAsync()
    {
        var user = await GetPrincipalAsync();
        return user.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    public async Task<string?> GetUserNameAsync()
    {
        var user = await GetPrincipalAsync();
        return user.Identity?.Name;
    }

    public async Task<bool> IsInRoleAsync(string role)
    {
        var user = await GetPrincipalAsync();
        return user.IsInRole(role);
    }

    public async Task<bool> IsSupportStaffAsync()
    {
        var user = await GetPrincipalAsync();
        return user.IsInRole(AppRoles.Admin) ||
               user.IsInRole(AppRoles.ITSupervisor) ||
               user.IsInRole(AppRoles.SupportAgent);
    }

    public async Task<bool> IsSupervisorOrAdminAsync()
    {
        var user = await GetPrincipalAsync();
        return user.IsInRole(AppRoles.Admin) || user.IsInRole(AppRoles.ITSupervisor);
    }
}
