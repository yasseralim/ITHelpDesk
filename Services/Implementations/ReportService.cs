using IThelp.Data;
using IThelp.Models.Constants;
using IThelp.Services.Interfaces;
using IThelp.Services.Security;
using IThelp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IThelp.Services.Implementations;

public class ReportService : IReportService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
    private readonly ICurrentUserService _currentUser;

    public ReportService(IDbContextFactory<ApplicationDbContext> dbFactory, ICurrentUserService currentUser)
    {
        _dbFactory = dbFactory;
        _currentUser = currentUser;
    }

    public async Task<GeneralReportVm> GetGeneralReportAsync(ReportFilterVm filter, CancellationToken ct = default)
    {
        if (!await _currentUser.IsSupervisorOrAdminAsync())
            throw new UnauthorizedAccessException("Reports require Admin or ITSupervisor role.");

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var query = db.Tickets.AsNoTracking();

        if (filter.FromDate.HasValue)
            query = query.Where(t => t.CreatedAt >= filter.FromDate.Value.Date);

        if (filter.ToDate.HasValue)
        {
            var endExclusive = filter.ToDate.Value.Date.AddDays(1);
            query = query.Where(t => t.CreatedAt < endExclusive);
        }

        if (filter.DepartmentId.HasValue)
            query = query.Where(t => t.CreatedByUser.DepartmentId == filter.DepartmentId.Value);

        if (!string.IsNullOrWhiteSpace(filter.SupportAgentId))
            query = query.Where(t => t.AssignedToUserId == filter.SupportAgentId);

        if (filter.CategoryId.HasValue)
            query = query.Where(t => t.CategoryId == filter.CategoryId.Value);

        if (filter.PriorityId.HasValue)
            query = query.Where(t => t.PriorityId == filter.PriorityId.Value);

        if (filter.StatusId.HasValue)
            query = query.Where(t => t.StatusId == filter.StatusId.Value);

        var now = DateTime.UtcNow;

        // Server-side SQL aggregations (never loads full entity rows into memory)
        var total = await query.CountAsync(ct);
        var report = new GeneralReportVm
        {
            TotalTickets = total,
            OpenTickets = await query.CountAsync(t => t.Status.Code != TicketStatusCodes.Closed && t.Status.Code != TicketStatusCodes.Resolved, ct),
            PendingTickets = await query.CountAsync(t => t.Status.Code == TicketStatusCodes.Pending, ct),
            ResolvedTickets = await query.CountAsync(t => t.Status.Code == TicketStatusCodes.Resolved, ct),
            ClosedTickets = await query.CountAsync(t => t.Status.Code == TicketStatusCodes.Closed, ct),
            UnassignedTickets = await query.CountAsync(t => t.AssignedToUserId == null, ct),
            ReopenedTickets = await query.CountAsync(t => t.ReopenCount > 0, ct),
            OverdueTickets = await query.CountAsync(t =>
                t.Status.Code != TicketStatusCodes.Resolved &&
                t.Status.Code != TicketStatusCodes.Closed &&
                ((t.ResponseDueAt != null && t.FirstResponseAt == null && t.ResponseDueAt < now) ||
                 (t.ResolutionDueAt != null && t.ResolvedAt == null && t.ResolutionDueAt < now)), ct)
        };

        // Average response & resolution hours computed in SQL via EF.Functions.DateDiffMinute
        var avgRespMinutes = await query
            .Where(t => t.FirstResponseAt != null)
            .Select(t => (double?)EF.Functions.DateDiffMinute(t.CreatedAt, t.FirstResponseAt!.Value))
            .AverageAsync(ct);

        var avgResMinutes = await query
            .Where(t => t.ResolvedAt != null)
            .Select(t => (double?)EF.Functions.DateDiffMinute(t.CreatedAt, t.ResolvedAt!.Value))
            .AverageAsync(ct);

        report.AvgResponseHours = avgRespMinutes.HasValue ? Math.Round(avgRespMinutes.Value / 60.0, 2) : null;
        report.AvgResolutionHours = avgResMinutes.HasValue ? Math.Round(avgResMinutes.Value / 60.0, 2) : null;

        report.ByStatus = await query
            .GroupBy(t => new { t.Status.Name, t.Status.NameAr, t.Status.SortOrder })
            .OrderBy(g => g.Key.SortOrder)
            .Select(g => new BreakdownItemVm
            {
                Label = g.Key.Name,
                LabelAr = g.Key.NameAr,
                Count = g.Count(),
                Percentage = total > 0 ? Math.Round(g.Count() * 100.0 / total, 1) : 0
            })
            .ToListAsync(ct);

        report.ByPriority = await query
            .GroupBy(t => new { t.Priority.Name, t.Priority.NameAr, t.Priority.Level })
            .OrderBy(g => g.Key.Level)
            .Select(g => new BreakdownItemVm
            {
                Label = g.Key.Name,
                LabelAr = g.Key.NameAr,
                Count = g.Count(),
                Percentage = total > 0 ? Math.Round(g.Count() * 100.0 / total, 1) : 0
            })
            .ToListAsync(ct);

        report.ByCategory = await query
            .GroupBy(t => new { t.Category.Name, t.Category.NameAr })
            .OrderByDescending(g => g.Count())
            .Select(g => new BreakdownItemVm
            {
                Label = g.Key.Name,
                LabelAr = g.Key.NameAr,
                Count = g.Count(),
                Percentage = total > 0 ? Math.Round(g.Count() * 100.0 / total, 1) : 0
            })
            .ToListAsync(ct);

        report.AgentPerformance = await query
            .Where(t => t.AssignedToUserId != null)
            .GroupBy(t => new { t.AssignedToUserId, t.AssignedToUser!.FullName })
            .Select(g => new AgentPerformanceVm
            {
                AgentId = g.Key.AssignedToUserId!,
                AgentName = g.Key.FullName,
                TotalAssigned = g.Count(),
                OpenCount = g.Count(t => t.Status.Code != TicketStatusCodes.Closed && t.Status.Code != TicketStatusCodes.Resolved),
                PendingCount = g.Count(t => t.Status.Code == TicketStatusCodes.Pending),
                ResolvedCount = g.Count(t => t.Status.Code == TicketStatusCodes.Resolved),
                ClosedCount = g.Count(t => t.Status.Code == TicketStatusCodes.Closed),
                ReopenedCount = g.Count(t => t.ReopenCount > 0),
                OverdueCount = g.Count(t =>
                    t.Status.Code != TicketStatusCodes.Resolved &&
                    t.Status.Code != TicketStatusCodes.Closed &&
                    ((t.ResponseDueAt != null && t.FirstResponseAt == null && t.ResponseDueAt < now) ||
                     (t.ResolutionDueAt != null && t.ResolvedAt == null && t.ResolutionDueAt < now))),
                AvgResponseHours = g.Where(t => t.FirstResponseAt != null)
                    .Select(t => (double?)EF.Functions.DateDiffMinute(t.CreatedAt, t.FirstResponseAt!.Value) / 60.0)
                    .Average(),
                AvgResolutionHours = g.Where(t => t.ResolvedAt != null)
                    .Select(t => (double?)EF.Functions.DateDiffMinute(t.CreatedAt, t.ResolvedAt!.Value) / 60.0)
                    .Average()
            })
            .OrderByDescending(a => a.TotalAssigned)
            .ToListAsync(ct);

        foreach (var agent in report.AgentPerformance)
        {
            if (agent.AvgResponseHours.HasValue) agent.AvgResponseHours = Math.Round(agent.AvgResponseHours.Value, 2);
            if (agent.AvgResolutionHours.HasValue) agent.AvgResolutionHours = Math.Round(agent.AvgResolutionHours.Value, 2);
        }

        return report;
    }
}
