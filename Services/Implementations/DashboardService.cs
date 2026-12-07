using IThelp.Data;
using IThelp.Models.Constants;
using IThelp.Services.Interfaces;
using IThelp.Services.Security;
using IThelp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IThelp.Services.Implementations;

public class DashboardService : IDashboardService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
    private readonly ICurrentUserService _currentUser;
    private readonly ISlaService _slaService;

    public DashboardService(
        IDbContextFactory<ApplicationDbContext> dbFactory,
        ICurrentUserService currentUser,
        ISlaService slaService)
    {
        _dbFactory = dbFactory;
        _currentUser = currentUser;
        _slaService = slaService;
    }

    public async Task<DashboardStatsVm> GetEmployeeDashboardAsync(CancellationToken ct = default)
    {
        var userId = await _currentUser.GetUserIdAsync();
        if (string.IsNullOrEmpty(userId)) return new DashboardStatsVm();

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var query = db.Tickets.AsNoTracking().Where(t => t.CreatedByUserId == userId);

        return await BuildStatsAsync(query, ct);
    }

    public async Task<DashboardStatsVm> GetSupportDashboardAsync(CancellationToken ct = default)
    {
        var userId = await _currentUser.GetUserIdAsync();
        if (string.IsNullOrEmpty(userId)) return new DashboardStatsVm();

        var isSupervisorOrAdmin = await _currentUser.IsSupervisorOrAdminAsync();
        var isAgent = await _currentUser.IsInRoleAsync(AppRoles.SupportAgent);

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var query = db.Tickets.AsNoTracking();

        if (!isSupervisorOrAdmin && isAgent)
        {
            query = query.Where(t => t.AssignedToUserId == userId);
        }
        else if (!isSupervisorOrAdmin)
        {
            query = query.Where(t => t.CreatedByUserId == userId);
        }

        return await BuildStatsAsync(query, ct);
    }

    private async Task<DashboardStatsVm> BuildStatsAsync(IQueryable<Models.Tickets.Ticket> query, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var statusCounts = await query
            .GroupBy(t => t.Status.Code)
            .Select(g => new { Code = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Code, x => x.Count, ct);

        var stats = new DashboardStatsVm
        {
            TotalTickets = statusCounts.Values.Sum(),
            NewTickets = statusCounts.GetValueOrDefault(TicketStatusCodes.New),
            AssignedTickets = statusCounts.GetValueOrDefault(TicketStatusCodes.Assigned),
            InProgressTickets = statusCounts.GetValueOrDefault(TicketStatusCodes.InProgress),
            PendingTickets = statusCounts.GetValueOrDefault(TicketStatusCodes.Pending),
            ResolvedTickets = statusCounts.GetValueOrDefault(TicketStatusCodes.Resolved),
            ClosedTickets = statusCounts.GetValueOrDefault(TicketStatusCodes.Closed),
            UnassignedTickets = await query.CountAsync(t => t.AssignedToUserId == null && t.Status.Code != TicketStatusCodes.Closed, ct),
            CriticalTickets = await query.CountAsync(t => t.Priority.Level == 4 && t.Status.Code != TicketStatusCodes.Closed && t.Status.Code != TicketStatusCodes.Resolved, ct),
            OverdueTickets = await query.CountAsync(t =>
                t.Status.Code != TicketStatusCodes.Resolved &&
                t.Status.Code != TicketStatusCodes.Closed &&
                ((t.ResponseDueAt != null && t.FirstResponseAt == null && t.ResponseDueAt < now) ||
                 (t.ResolutionDueAt != null && t.ResolvedAt == null && t.ResolutionDueAt < now)), ct)
        };

        stats.RecentTickets = await query
            .OrderByDescending(t => t.UpdatedAt)
            .Take(8)
            .Select(t => new TicketListItemVm
            {
                Id = t.Id,
                TicketNumber = t.TicketNumber,
                Title = t.Title,
                CategoryName = t.Category.Name,
                CategoryNameAr = t.Category.NameAr,
                PriorityId = t.PriorityId,
                PriorityName = t.Priority.Name,
                PriorityNameAr = t.Priority.NameAr,
                PriorityLevel = t.Priority.Level,
                StatusId = t.StatusId,
                StatusCode = t.Status.Code,
                StatusName = t.Status.Name,
                StatusNameAr = t.Status.NameAr,
                CreatedByName = t.CreatedByUser.FullName,
                AssignedToName = t.AssignedToUser != null ? t.AssignedToUser.FullName : null,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt,
                ResponseDueAt = t.ResponseDueAt,
                ResolutionDueAt = t.ResolutionDueAt,
                FirstResponseAt = t.FirstResponseAt,
                ResolvedAt = t.ResolvedAt
            })
            .ToListAsync(ct);

        foreach (var item in stats.RecentTickets)
        {
            item.IsOverdue = _slaService.IsOverdue(item.ResponseDueAt, item.ResolutionDueAt, item.FirstResponseAt, item.ResolvedAt, item.StatusCode, now);
            item.SlaStatus = item.IsOverdue ? "Breached" : (item.StatusCode is TicketStatusCodes.Resolved or TicketStatusCodes.Closed ? "Met" : "OnTrack");
        }

        return stats;
    }
}
