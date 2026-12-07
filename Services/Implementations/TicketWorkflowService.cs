using IThelp.Data;
using IThelp.Models.Constants;
using IThelp.Models.Tickets;
using IThelp.Services.Interfaces;
using IThelp.Services.Security;
using IThelp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace IThelp.Services.Implementations;

public class TicketWorkflowService : ITicketWorkflowService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuthorizationService _authorizationService;
    private readonly INotificationService _notificationService;
    private readonly ISystemSettingService _settings;
    private readonly ILogger<TicketWorkflowService> _logger;

    private static readonly Dictionary<string, string[]> ValidTransitions = new(StringComparer.OrdinalIgnoreCase)
    {
        [TicketStatusCodes.New] = [TicketStatusCodes.Assigned],
        [TicketStatusCodes.Assigned] = [TicketStatusCodes.InProgress, TicketStatusCodes.Pending],
        [TicketStatusCodes.InProgress] = [TicketStatusCodes.Pending, TicketStatusCodes.Resolved],
        [TicketStatusCodes.Pending] = [TicketStatusCodes.InProgress, TicketStatusCodes.Resolved],
        [TicketStatusCodes.Resolved] = [TicketStatusCodes.Closed, TicketStatusCodes.InProgress],
        [TicketStatusCodes.Closed] = [TicketStatusCodes.InProgress] // Reopen by supervisor/admin only
    };

    public TicketWorkflowService(
        IDbContextFactory<ApplicationDbContext> dbFactory,
        ICurrentUserService currentUser,
        IAuthorizationService authorizationService,
        INotificationService notificationService,
        ISystemSettingService settings,
        ILogger<TicketWorkflowService> logger)
    {
        _dbFactory = dbFactory;
        _currentUser = currentUser;
        _authorizationService = authorizationService;
        _notificationService = notificationService;
        _settings = settings;
        _logger = logger;
    }

    public bool CanTransition(
        string currentStatusCode,
        string targetStatusCode,
        bool isSupervisorOrAdmin,
        bool isAssignedAgent,
        bool isOwner,
        bool allowEmployeeReopen)
    {
        if (string.Equals(currentStatusCode, targetStatusCode, StringComparison.OrdinalIgnoreCase))
            return false;

        if (!ValidTransitions.TryGetValue(currentStatusCode, out var allowed) ||
            !allowed.Contains(targetStatusCode, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        // Rule: Cannot close a New ticket without processing (already prevented by ValidTransitions)
        // Rule: Reopening from Resolved or Closed
        if (targetStatusCode == TicketStatusCodes.InProgress &&
            (currentStatusCode == TicketStatusCodes.Resolved || currentStatusCode == TicketStatusCodes.Closed))
        {
            if (isSupervisorOrAdmin) return true;
            if (isOwner && currentStatusCode == TicketStatusCodes.Resolved && allowEmployeeReopen) return true;
            return false;
        }

        // Rule: Closing a Resolved ticket
        if (targetStatusCode == TicketStatusCodes.Closed && currentStatusCode == TicketStatusCodes.Resolved)
        {
            return isSupervisorOrAdmin || isAssignedAgent || isOwner;
        }

        // Standard support workflow transitions (Assigned -> InProgress -> Pending -> Resolved)
        return isSupervisorOrAdmin || isAssignedAgent;
    }

    public IReadOnlyList<string> GetAllowedNextStatusCodes(
        string currentStatusCode,
        bool isSupervisorOrAdmin,
        bool isAssignedAgent,
        bool isOwner,
        bool allowEmployeeReopen)
    {
        if (!ValidTransitions.TryGetValue(currentStatusCode, out var candidates))
            return Array.Empty<string>();

        return candidates
            .Where(target => target != TicketStatusCodes.Assigned) // Assignment happens through AssignTicketAsync
            .Where(target => CanTransition(currentStatusCode, target, isSupervisorOrAdmin, isAssignedAgent, isOwner, allowEmployeeReopen))
            .ToList();
    }

    public async Task<ServiceResult> TransitionStatusAsync(
        int ticketId,
        string targetStatusCode,
        byte[] rowVersion,
        string? notes = null,
        CancellationToken ct = default)
    {
        var principal = await _currentUser.GetPrincipalAsync();
        var userId = await _currentUser.GetUserIdAsync();
        if (string.IsNullOrEmpty(userId))
            return ServiceResult.Fail("Unauthorized");

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var ticket = await db.Tickets
            .Include(t => t.Status)
            .FirstOrDefaultAsync(t => t.Id == ticketId, ct);

        if (ticket is null)
            return ServiceResult.Fail("TicketNotFound");

        var isReopen = targetStatusCode == TicketStatusCodes.InProgress &&
                       (ticket.Status.Code == TicketStatusCodes.Resolved || ticket.Status.Code == TicketStatusCodes.Closed);
        var isClose = targetStatusCode == TicketStatusCodes.Closed;

        var requirement = isReopen
            ? TicketOperations.Reopen
            : isClose
                ? TicketOperations.Close
                : TicketOperations.UpdateStatus;

        var auth = await _authorizationService.AuthorizeAsync(principal, ticket, requirement);
        if (!auth.Succeeded)
            return ServiceResult.Fail("AccessDenied");

        var isSupervisorOrAdmin = await _currentUser.IsSupervisorOrAdminAsync();
        var isAssignedAgent = string.Equals(ticket.AssignedToUserId, userId, StringComparison.Ordinal);
        var isOwner = string.Equals(ticket.CreatedByUserId, userId, StringComparison.Ordinal);
        var allowEmployeeReopen = await _settings.GetBoolAsync(SettingKeys.AllowEmployeeReopen, true, ct);

        if (!CanTransition(ticket.Status.Code, targetStatusCode, isSupervisorOrAdmin, isAssignedAgent, isOwner, allowEmployeeReopen))
            return ServiceResult.Fail("InvalidStatusTransition");

        var targetStatus = await db.TicketStatuses.FirstOrDefaultAsync(s => s.Code == targetStatusCode, ct);
        if (targetStatus is null)
            return ServiceResult.Fail("InvalidStatus");

        var oldStatusName = ticket.Status.Name;
        var now = DateTime.UtcNow;

        db.Entry(ticket).Property(t => t.RowVersion).OriginalValue = rowVersion;
        ticket.StatusId = targetStatus.Id;
        ticket.UpdatedAt = now;

        if (targetStatusCode == TicketStatusCodes.InProgress && !ticket.FirstResponseAt.HasValue && (isAssignedAgent || isSupervisorOrAdmin))
        {
            ticket.FirstResponseAt = now;
        }

        string actionType = TicketActionTypes.StatusChanged;
        if (targetStatusCode == TicketStatusCodes.Resolved)
        {
            ticket.ResolvedAt = now;
            actionType = TicketActionTypes.TicketResolved;
        }
        else if (targetStatusCode == TicketStatusCodes.Closed)
        {
            ticket.ClosedAt = now;
            actionType = TicketActionTypes.TicketClosed;
        }
        else if (isReopen)
        {
            ticket.ReopenCount++;
            ticket.ResolvedAt = null;
            ticket.ClosedAt = null;
            actionType = TicketActionTypes.TicketReopened;
        }

        db.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticket.Id,
            UserId = userId,
            ActionType = actionType,
            OldValue = oldStatusName,
            NewValue = targetStatus.Name,
            Details = notes,
            CreatedAt = now
        });

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict updating status for ticket {TicketId}", ticketId);
            return ServiceResult.Fail("ConcurrencyConflict");
        }

        // Send notifications
        var notifTitle = $"{ticket.TicketNumber}: {actionType}";
        var notifMsg = $"{oldStatusName} -> {targetStatus.Name}" + (string.IsNullOrWhiteSpace(notes) ? "" : $" ({notes})");

        if (!string.Equals(ticket.CreatedByUserId, userId, StringComparison.Ordinal))
        {
            await _notificationService.CreateNotificationAsync(ticket.CreatedByUserId, ticket.Id, notifTitle, notifMsg, ct);
        }
        if (!string.IsNullOrEmpty(ticket.AssignedToUserId) && !string.Equals(ticket.AssignedToUserId, userId, StringComparison.Ordinal))
        {
            await _notificationService.CreateNotificationAsync(ticket.AssignedToUserId, ticket.Id, notifTitle, notifMsg, ct);
        }

        return ServiceResult.Ok();
    }
}
