using IThelp.Data;
using IThelp.Models.Constants;
using IThelp.Models.Tickets;
using IThelp.Services.Interfaces;
using IThelp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IThelp.Services.Implementations;

/// <summary>
/// Evaluates Priority-based SLA targets (Response Time & Resolution Time).
/// Architecture note: Currently calculates calendar UTC hours. Prepared for future
/// business-hours / holiday calendar injection without altering the service contract.
/// </summary>
public class SlaService : ISlaService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;

    public SlaService(IDbContextFactory<ApplicationDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<(DateTime ResponseDueAt, DateTime ResolutionDueAt)> CalculateDueDatesAsync(
        int priorityId,
        DateTime createdAtUtc,
        CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var priority = await db.TicketPriorities
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == priorityId, ct);

        var responseHours = priority?.ResponseTimeHours ?? 8;
        var resolutionHours = priority?.ResolutionTimeHours ?? 24;

        // Allow SystemSettings overrides if configured
        var settings = await db.SystemSettings
            .AsNoTracking()
            .Where(s => s.SettingKey.StartsWith("Sla"))
            .ToDictionaryAsync(s => s.SettingKey, s => s.SettingValue, ct);

        if (priority is not null)
        {
            var (respKey, resKey) = priority.Name switch
            {
                "Low" => (SettingKeys.SlaLowResponseHours, SettingKeys.SlaLowResolutionHours),
                "Normal" => (SettingKeys.SlaNormalResponseHours, SettingKeys.SlaNormalResolutionHours),
                "High" => (SettingKeys.SlaHighResponseHours, SettingKeys.SlaHighResolutionHours),
                "Critical" => (SettingKeys.SlaCriticalResponseHours, SettingKeys.SlaCriticalResolutionHours),
                _ => ("", "")
            };

            if (!string.IsNullOrEmpty(respKey) && settings.TryGetValue(respKey, out var rVal) && int.TryParse(rVal, out var rh) && rh > 0)
                responseHours = rh;

            if (!string.IsNullOrEmpty(resKey) && settings.TryGetValue(resKey, out var sVal) && int.TryParse(sVal, out var sh) && sh > 0)
                resolutionHours = sh;
        }

        return (createdAtUtc.AddHours(responseHours), createdAtUtc.AddHours(resolutionHours));
    }

    public SlaInfoVm EvaluateSla(Ticket ticket, DateTime? utcNow = null)
    {
        var now = utcNow ?? DateTime.UtcNow;
        var statusCode = ticket.Status?.Code ?? TicketStatusCodes.New;
        var isCompleted = statusCode is TicketStatusCodes.Resolved or TicketStatusCodes.Closed;

        var info = new SlaInfoVm
        {
            ResponseDueAt = ticket.ResponseDueAt,
            ResolutionDueAt = ticket.ResolutionDueAt,
            FirstResponseDuration = ticket.FirstResponseAt.HasValue
                ? ticket.FirstResponseAt.Value - ticket.CreatedAt
                : null,
            ResolutionDuration = ticket.ResolvedAt.HasValue
                ? ticket.ResolvedAt.Value - ticket.CreatedAt
                : null
        };

        if (ticket.ResponseDueAt.HasValue)
        {
            info.IsResponseBreached = ticket.FirstResponseAt.HasValue
                ? ticket.FirstResponseAt.Value > ticket.ResponseDueAt.Value
                : !isCompleted && now > ticket.ResponseDueAt.Value;
        }

        if (ticket.ResolutionDueAt.HasValue)
        {
            info.IsResolutionBreached = ticket.ResolvedAt.HasValue
                ? ticket.ResolvedAt.Value > ticket.ResolutionDueAt.Value
                : !isCompleted && now > ticket.ResolutionDueAt.Value;
        }

        if (info.IsResponseBreached || info.IsResolutionBreached)
        {
            info.StatusCode = "Breached";
        }
        else if (isCompleted)
        {
            info.StatusCode = "Met";
        }
        else if (ticket.ResolutionDueAt.HasValue)
        {
            var totalSpan = (ticket.ResolutionDueAt.Value - ticket.CreatedAt).TotalMinutes;
            var remaining = (ticket.ResolutionDueAt.Value - now).TotalMinutes;
            if (totalSpan > 0 && remaining / totalSpan <= 0.25)
            {
                info.IsAtRisk = true;
                info.StatusCode = "AtRisk";
            }
            else
            {
                info.StatusCode = "OnTrack";
            }
        }

        return info;
    }

    public bool IsOverdue(
        DateTime? responseDueAt,
        DateTime? resolutionDueAt,
        DateTime? firstResponseAt,
        DateTime? resolvedAt,
        string statusCode,
        DateTime? utcNow = null)
    {
        if (statusCode is TicketStatusCodes.Resolved or TicketStatusCodes.Closed)
        {
            return false;
        }

        var now = utcNow ?? DateTime.UtcNow;
        var responseOverdue = responseDueAt.HasValue && !firstResponseAt.HasValue && now > responseDueAt.Value;
        var resolutionOverdue = resolutionDueAt.HasValue && !resolvedAt.HasValue && now > resolutionDueAt.Value;
        return responseOverdue || resolutionOverdue;
    }
}
