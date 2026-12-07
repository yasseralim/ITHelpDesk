using System.Security.Claims;
using IThelp.Models.Constants;
using IThelp.Models.Tickets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace IThelp.Services.Security;

public static class AuthorizationPolicies
{
    public const string RequireAdmin = "RequireAdmin";
    public const string RequireSupervisorOrAdmin = "RequireSupervisorOrAdmin";
    public const string RequireSupportStaff = "RequireSupportStaff";
    public const string RequireAuthenticatedActive = "RequireAuthenticatedActive";

    public static void AddApplicationPolicies(this AuthorizationOptions options)
    {
        options.AddPolicy(RequireAdmin, policy =>
            policy.RequireAuthenticatedUser().RequireRole(AppRoles.Admin));

        options.AddPolicy(RequireSupervisorOrAdmin, policy =>
            policy.RequireAuthenticatedUser().RequireRole(AppRoles.Admin, AppRoles.ITSupervisor));

        options.AddPolicy(RequireSupportStaff, policy =>
            policy.RequireAuthenticatedUser().RequireRole(AppRoles.Admin, AppRoles.ITSupervisor, AppRoles.SupportAgent));

        options.AddPolicy(RequireAuthenticatedActive, policy =>
            policy.RequireAuthenticatedUser());
    }
}

public static class TicketOperations
{
    public static readonly OperationAuthorizationRequirement View = new() { Name = nameof(View) };
    public static readonly OperationAuthorizationRequirement Comment = new() { Name = nameof(Comment) };
    public static readonly OperationAuthorizationRequirement AddInternalNote = new() { Name = nameof(AddInternalNote) };
    public static readonly OperationAuthorizationRequirement UpdateStatus = new() { Name = nameof(UpdateStatus) };
    public static readonly OperationAuthorizationRequirement Assign = new() { Name = nameof(Assign) };
    public static readonly OperationAuthorizationRequirement ChangePriority = new() { Name = nameof(ChangePriority) };
    public static readonly OperationAuthorizationRequirement Reopen = new() { Name = nameof(Reopen) };
    public static readonly OperationAuthorizationRequirement Close = new() { Name = nameof(Close) };
    public static readonly OperationAuthorizationRequirement DownloadAttachment = new() { Name = nameof(DownloadAttachment) };
}

public class TicketAuthorizationHandler : AuthorizationHandler<OperationAuthorizationRequirement, Ticket>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OperationAuthorizationRequirement requirement,
        Ticket resource)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Task.CompletedTask;
        }

        var isAdmin = context.User.IsInRole(AppRoles.Admin);
        var isSupervisor = context.User.IsInRole(AppRoles.ITSupervisor);
        var isAgent = context.User.IsInRole(AppRoles.SupportAgent);
        var isOwner = string.Equals(resource.CreatedByUserId, userId, StringComparison.Ordinal);
        var isAssignedAgent = isAgent && string.Equals(resource.AssignedToUserId, userId, StringComparison.Ordinal);

        if (isAdmin)
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        switch (requirement.Name)
        {
            case nameof(TicketOperations.View):
            case nameof(TicketOperations.DownloadAttachment):
                if (isSupervisor || isAssignedAgent || isOwner)
                {
                    context.Succeed(requirement);
                }
                break;

            case nameof(TicketOperations.Comment):
                if (isSupervisor || isAssignedAgent || isOwner)
                {
                    context.Succeed(requirement);
                }
                break;

            case nameof(TicketOperations.AddInternalNote):
                if (isSupervisor || isAssignedAgent)
                {
                    context.Succeed(requirement);
                }
                break;

            case nameof(TicketOperations.UpdateStatus):
                if (isSupervisor || isAssignedAgent)
                {
                    context.Succeed(requirement);
                }
                break;

            case nameof(TicketOperations.Assign):
            case nameof(TicketOperations.ChangePriority):
                if (isSupervisor)
                {
                    context.Succeed(requirement);
                }
                break;

            case nameof(TicketOperations.Reopen):
                if (isSupervisor || isOwner)
                {
                    context.Succeed(requirement);
                }
                break;

            case nameof(TicketOperations.Close):
                if (isSupervisor || isAssignedAgent || isOwner)
                {
                    context.Succeed(requirement);
                }
                break;
        }

        return Task.CompletedTask;
    }
}
