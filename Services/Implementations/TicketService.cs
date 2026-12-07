using IThelp.Data;
using IThelp.Models.Constants;
using IThelp.Models.Tickets;
using IThelp.Services.Interfaces;
using IThelp.Services.Security;
using IThelp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace IThelp.Services.Implementations;

public class TicketService : ITicketService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuthorizationService _authorizationService;
    private readonly ISlaService _slaService;
    private readonly INotificationService _notificationService;
    private readonly ISystemSettingService _settings;
    private readonly ILogger<TicketService> _logger;

    public TicketService(
        IDbContextFactory<ApplicationDbContext> dbFactory,
        ICurrentUserService currentUser,
        IAuthorizationService authorizationService,
        ISlaService slaService,
        INotificationService notificationService,
        ISystemSettingService settings,
        ILogger<TicketService> logger)
    {
        _dbFactory = dbFactory;
        _currentUser = currentUser;
        _authorizationService = authorizationService;
        _slaService = slaService;
        _notificationService = notificationService;
        _settings = settings;
        _logger = logger;
    }

    public async Task<ServiceResult<int>> CreateTicketAsync(CreateTicketVm model, CancellationToken ct = default)
    {
        var userId = await _currentUser.GetUserIdAsync();
        if (string.IsNullOrEmpty(userId))
            return ServiceResult<int>.Fail("Unauthorized");

        await using var db = await _dbFactory.CreateDbContextAsync(ct);

        var activeUser = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId && u.IsActive, ct);
        if (activeUser is null)
            return ServiceResult<int>.Fail("AccountInactive");

        var newStatus = await db.TicketStatuses.AsNoTracking().FirstOrDefaultAsync(s => s.Code == TicketStatusCodes.New, ct);
        if (newStatus is null)
            return ServiceResult<int>.Fail("SystemNotSeeded");

        var prefix = await _settings.GetValueAsync(SettingKeys.TicketPrefix, "IT", ct);
        if (string.IsNullOrWhiteSpace(prefix)) prefix = "IT";

        var now = DateTime.UtcNow;
        var (responseDue, resolutionDue) = await _slaService.CalculateDueDatesAsync(model.PriorityId, now, ct);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var ticketNumber = await GenerateNextTicketNumberAsync(db, prefix, now.Year, ct);

            var ticket = new Ticket
            {
                TicketNumber = ticketNumber,
                Title = model.Title.Trim(),
                Description = model.Description.Trim(),
                CreatedByUserId = userId, // Always forced to logged-in user
                AssignedToUserId = null,  // Never assigned by employee; manual assignment only
                CategoryId = model.CategoryId,
                PriorityId = model.PriorityId,
                StatusId = newStatus.Id,
                CreatedAt = now,
                UpdatedAt = now,
                ResponseDueAt = responseDue,
                ResolutionDueAt = resolutionDue,
                IsDeleted = false
            };

            db.Tickets.Add(ticket);
            await db.SaveChangesAsync(ct);

            db.TicketHistories.Add(new TicketHistory
            {
                TicketId = ticket.Id,
                UserId = userId,
                ActionType = TicketActionTypes.TicketCreated,
                NewValue = ticketNumber,
                Details = ticket.Title,
                CreatedAt = now
            });

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            await _notificationService.NotifySupervisorsAsync(
                ticket.Id,
                $"New Ticket: {ticketNumber}",
                $"{activeUser.FullName}: {ticket.Title}",
                ct);

            return ServiceResult<int>.Ok(ticket.Id);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(ct);
            _logger.LogError(ex, "Error creating ticket for user {UserId}", userId);
            return ServiceResult<int>.Fail("CreateTicketFailed");
        }
    }

    private static async Task<string> GenerateNextTicketNumberAsync(ApplicationDbContext db, string prefix, int year, CancellationToken ct)
    {
        // Concurrency-safe atomic sequence increment using SQL Server UPDLOCK + HOLDLOCK
        var rows = await db.TicketSequences
            .FromSqlInterpolated($"SELECT [Year], [LastNumber] FROM [dbo].[TicketSequences] WITH (UPDLOCK, HOLDLOCK) WHERE [Year] = {year}")
            .ToListAsync(ct);

        int nextNumber;
        if (rows.Count == 0)
        {
            nextNumber = 1;
            db.TicketSequences.Add(new TicketSequence { Year = year, LastNumber = nextNumber });
        }
        else
        {
            var seq = rows[0];
            seq.LastNumber++;
            nextNumber = seq.LastNumber;
        }

        await db.SaveChangesAsync(ct);
        return $"{prefix.Trim().ToUpperInvariant()}-{year}-{nextNumber:D6}";
    }

    public async Task<PagedResult<TicketListItemVm>> GetMyTicketsAsync(TicketFilterVm filter, CancellationToken ct = default)
    {
        var userId = await _currentUser.GetUserIdAsync();
        if (string.IsNullOrEmpty(userId))
            return new PagedResult<TicketListItemVm>();

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var query = db.Tickets
            .AsNoTracking()
            .Where(t => t.CreatedByUserId == userId);

        return await ExecuteTicketQueryAsync(query, filter, ct);
    }

    public async Task<PagedResult<TicketListItemVm>> GetTicketsAsync(TicketFilterVm filter, CancellationToken ct = default)
    {
        var userId = await _currentUser.GetUserIdAsync();
        if (string.IsNullOrEmpty(userId))
            return new PagedResult<TicketListItemVm>();

        var isSupervisorOrAdmin = await _currentUser.IsSupervisorOrAdminAsync();
        var isAgent = await _currentUser.IsInRoleAsync(AppRoles.SupportAgent);

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        IQueryable<Ticket> query = db.Tickets.AsNoTracking();

        // Strict server-side scope enforcement
        if (isSupervisorOrAdmin)
        {
            // Can see all tickets
        }
        else if (isAgent)
        {
            // SupportAgent sees ONLY tickets assigned to them
            query = query.Where(t => t.AssignedToUserId == userId);
        }
        else
        {
            // Employee sees ONLY their own tickets
            query = query.Where(t => t.CreatedByUserId == userId);
        }

        return await ExecuteTicketQueryAsync(query, filter, ct);
    }

    private async Task<PagedResult<TicketListItemVm>> ExecuteTicketQueryAsync(
        IQueryable<Ticket> query,
        TicketFilterVm filter,
        CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim();
            query = query.Where(t =>
                t.TicketNumber.Contains(term) ||
                t.Title.Contains(term) ||
                t.CreatedByUser.FullName.Contains(term));
        }

        if (filter.StatusId.HasValue)
            query = query.Where(t => t.StatusId == filter.StatusId.Value);

        if (filter.PriorityId.HasValue)
            query = query.Where(t => t.PriorityId == filter.PriorityId.Value);

        if (filter.CategoryId.HasValue)
            query = query.Where(t => t.CategoryId == filter.CategoryId.Value);

        if (filter.OnlyUnassigned)
            query = query.Where(t => t.AssignedToUserId == null);
        else if (!string.IsNullOrWhiteSpace(filter.AssignedToUserId))
            query = query.Where(t => t.AssignedToUserId == filter.AssignedToUserId);

        var now = DateTime.UtcNow;
        if (filter.OnlyOverdue)
        {
            query = query.Where(t =>
                t.Status.Code != TicketStatusCodes.Resolved &&
                t.Status.Code != TicketStatusCodes.Closed &&
                ((t.ResponseDueAt != null && t.FirstResponseAt == null && t.ResponseDueAt < now) ||
                 (t.ResolutionDueAt != null && t.ResolvedAt == null && t.ResolutionDueAt < now)));
        }

        var totalCount = await query.CountAsync(ct);

        query = (filter.SortBy, filter.SortDescending) switch
        {
            ("TicketNumber", true) => query.OrderByDescending(t => t.TicketNumber),
            ("TicketNumber", false) => query.OrderBy(t => t.TicketNumber),
            ("Priority", true) => query.OrderByDescending(t => t.Priority.Level).ThenByDescending(t => t.CreatedAt),
            ("Priority", false) => query.OrderBy(t => t.Priority.Level).ThenByDescending(t => t.CreatedAt),
            ("Status", true) => query.OrderByDescending(t => t.Status.SortOrder),
            ("Status", false) => query.OrderBy(t => t.Status.SortOrder),
            ("UpdatedAt", true) => query.OrderByDescending(t => t.UpdatedAt),
            ("UpdatedAt", false) => query.OrderBy(t => t.UpdatedAt),
            (_, false) => query.OrderBy(t => t.CreatedAt),
            _ => query.OrderByDescending(t => t.CreatedAt)
        };

        var page = Math.Max(1, filter.PageNumber);
        var pageSize = Math.Clamp(filter.PageSize, 5, 100);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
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
                AssignedToUserId = t.AssignedToUserId,
                AssignedToName = t.AssignedToUser != null ? t.AssignedToUser.FullName : null,
                CreatedAt = t.CreatedAt,
                UpdatedAt = t.UpdatedAt,
                ResponseDueAt = t.ResponseDueAt,
                ResolutionDueAt = t.ResolutionDueAt,
                FirstResponseAt = t.FirstResponseAt,
                ResolvedAt = t.ResolvedAt
            })
            .ToListAsync(ct);

        foreach (var item in items)
        {
            item.IsOverdue = _slaService.IsOverdue(
                item.ResponseDueAt, item.ResolutionDueAt,
                item.FirstResponseAt, item.ResolvedAt,
                item.StatusCode, now);

            item.SlaStatus = item.IsOverdue
                ? "Breached"
                : item.StatusCode is TicketStatusCodes.Resolved or TicketStatusCodes.Closed
                    ? "Met"
                    : "OnTrack";
        }

        return new PagedResult<TicketListItemVm>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize
        };
    }

    public async Task<ServiceResult<TicketDetailVm>> GetTicketDetailsAsync(int ticketId, CancellationToken ct = default)
    {
        var principal = await _currentUser.GetPrincipalAsync();
        var isSupportStaff = await _currentUser.IsSupportStaffAsync();

        await using var db = await _dbFactory.CreateDbContextAsync(ct);

        var ticket = await db.Tickets
            .AsNoTracking()
            .Include(t => t.CreatedByUser).ThenInclude(u => u.Department)
            .Include(t => t.AssignedToUser)
            .Include(t => t.Category)
            .Include(t => t.Priority)
            .Include(t => t.Status)
            .FirstOrDefaultAsync(t => t.Id == ticketId, ct);

        if (ticket is null)
            return ServiceResult<TicketDetailVm>.Fail("TicketNotFound");

        // Resource-based authorization check: prevents URL ID tampering
        var auth = await _authorizationService.AuthorizeAsync(principal, ticket, TicketOperations.View);
        if (!auth.Succeeded)
            return ServiceResult<TicketDetailVm>.Fail("AccessDenied");

        // Internal comments are NEVER returned to Employees
        var commentsQuery = db.TicketComments
            .AsNoTracking()
            .Where(c => c.TicketId == ticketId);

        if (!isSupportStaff)
            commentsQuery = commentsQuery.Where(c => !c.IsInternal);

        var comments = await commentsQuery
            .OrderBy(c => c.CreatedAt)
            .Select(c => new TicketCommentVm
            {
                Id = c.Id,
                UserId = c.UserId,
                UserFullName = c.User.FullName,
                CommentText = c.CommentText,
                IsInternal = c.IsInternal,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync(ct);

        var attachmentsQuery = db.TicketAttachments
            .AsNoTracking()
            .Where(a => a.TicketId == ticketId);

        if (!isSupportStaff)
            attachmentsQuery = attachmentsQuery.Where(a => a.Comment == null || !a.Comment.IsInternal);

        var attachments = await attachmentsQuery
            .OrderByDescending(a => a.UploadedAt)
            .Select(a => new TicketAttachmentVm
            {
                Id = a.Id,
                TicketId = a.TicketId,
                CommentId = a.CommentId,
                OriginalFileName = a.OriginalFileName,
                ContentType = a.ContentType,
                FileSize = a.FileSize,
                UploadedByName = a.UploadedByUser.FullName,
                UploadedAt = a.UploadedAt
            })
            .ToListAsync(ct);

        var history = await db.TicketHistories
            .AsNoTracking()
            .Where(h => h.TicketId == ticketId)
            .OrderByDescending(h => h.CreatedAt)
            .Select(h => new TicketHistoryVm
            {
                Id = h.Id,
                UserFullName = h.User.FullName,
                ActionType = h.ActionType,
                OldValue = h.OldValue,
                NewValue = h.NewValue,
                Details = h.Details,
                CreatedAt = h.CreatedAt
            })
            .ToListAsync(ct);

        var assignmentHistory = isSupportStaff
            ? await db.TicketAssignmentHistories
                .AsNoTracking()
                .Where(h => h.TicketId == ticketId)
                .OrderByDescending(h => h.AssignedAt)
                .Select(h => new TicketAssignmentHistoryVm
                {
                    Id = h.Id,
                    AssignedFromName = h.AssignedFromUser != null ? h.AssignedFromUser.FullName : null,
                    AssignedToName = h.AssignedToUser.FullName,
                    AssignedByName = h.AssignedByUser.FullName,
                    AssignedAt = h.AssignedAt,
                    Notes = h.Notes
                })
                .ToListAsync(ct)
            : new List<TicketAssignmentHistoryVm>();

        var vm = new TicketDetailVm
        {
            Id = ticket.Id,
            TicketNumber = ticket.TicketNumber,
            Title = ticket.Title,
            Description = ticket.Description,
            CreatedByUserId = ticket.CreatedByUserId,
            CreatedByName = ticket.CreatedByUser.FullName,
            CreatedByEmail = ticket.CreatedByUser.Email,
            CreatedByDepartment = ticket.CreatedByUser.Department?.DepartmentName,
            AssignedToUserId = ticket.AssignedToUserId,
            AssignedToName = ticket.AssignedToUser?.FullName,
            CategoryId = ticket.CategoryId,
            CategoryName = ticket.Category.Name,
            CategoryNameAr = ticket.Category.NameAr,
            PriorityId = ticket.PriorityId,
            PriorityName = ticket.Priority.Name,
            PriorityNameAr = ticket.Priority.NameAr,
            PriorityLevel = ticket.Priority.Level,
            StatusId = ticket.StatusId,
            StatusCode = ticket.Status.Code,
            StatusName = ticket.Status.Name,
            StatusNameAr = ticket.Status.NameAr,
            StatusIsFinal = ticket.Status.IsFinal,
            CreatedAt = ticket.CreatedAt,
            UpdatedAt = ticket.UpdatedAt,
            AssignedAt = ticket.AssignedAt,
            FirstResponseAt = ticket.FirstResponseAt,
            ResolvedAt = ticket.ResolvedAt,
            ClosedAt = ticket.ClosedAt,
            ResponseDueAt = ticket.ResponseDueAt,
            ResolutionDueAt = ticket.ResolutionDueAt,
            ReopenCount = ticket.ReopenCount,
            RowVersion = ticket.RowVersion,
            Sla = _slaService.EvaluateSla(ticket),
            Comments = comments,
            Attachments = attachments,
            History = history,
            AssignmentHistory = assignmentHistory
        };

        return ServiceResult<TicketDetailVm>.Ok(vm);
    }

    public async Task<ServiceResult> AssignTicketAsync(
        int ticketId,
        string targetAgentUserId,
        byte[] rowVersion,
        string? notes = null,
        CancellationToken ct = default)
    {
        var principal = await _currentUser.GetPrincipalAsync();
        var supervisorId = await _currentUser.GetUserIdAsync();
        if (string.IsNullOrEmpty(supervisorId))
            return ServiceResult.Fail("Unauthorized");

        await using var db = await _dbFactory.CreateDbContextAsync(ct);

        var ticket = await db.Tickets
            .Include(t => t.Status)
            .Include(t => t.AssignedToUser)
            .FirstOrDefaultAsync(t => t.Id == ticketId, ct);

        if (ticket is null)
            return ServiceResult.Fail("TicketNotFound");

        var auth = await _authorizationService.AuthorizeAsync(principal, ticket, TicketOperations.Assign);
        if (!auth.Succeeded)
            return ServiceResult.Fail("AccessDenied");

        // Validate target agent is active and holds SupportAgent, ITSupervisor, or Admin role
        var targetAgent = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == targetAgentUserId && u.IsActive, ct);
        if (targetAgent is null)
            return ServiceResult.Fail("AgentInactiveOrNotFound");

        var validRoleIds = await db.Roles
            .AsNoTracking()
            .Where(r => r.Name == AppRoles.SupportAgent || r.Name == AppRoles.ITSupervisor || r.Name == AppRoles.Admin)
            .Select(r => r.Id)
            .ToListAsync(ct);

        var hasSupportRole = await db.UserRoles
            .AsNoTracking()
            .AnyAsync(ur => ur.UserId == targetAgentUserId && validRoleIds.Contains(ur.RoleId), ct);

        if (!hasSupportRole)
            return ServiceResult.Fail("UserNotSupportAgent");

        var assignedStatus = await db.TicketStatuses.AsNoTracking().FirstOrDefaultAsync(s => s.Code == TicketStatusCodes.Assigned, ct);
        if (assignedStatus is null)
            return ServiceResult.Fail("SystemNotSeeded");

        var previousAgentId = ticket.AssignedToUserId;
        var previousAgentName = ticket.AssignedToUser?.FullName;
        var isReassignment = !string.IsNullOrEmpty(previousAgentId);
        var now = DateTime.UtcNow;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            db.Entry(ticket).Property(t => t.RowVersion).OriginalValue = rowVersion;
            ticket.AssignedToUserId = targetAgentUserId;
            ticket.AssignedAt = now;
            ticket.UpdatedAt = now;

            if (ticket.Status.Code == TicketStatusCodes.New)
            {
                ticket.StatusId = assignedStatus.Id;
            }

            db.TicketAssignmentHistories.Add(new TicketAssignmentHistory
            {
                TicketId = ticket.Id,
                AssignedFromUserId = previousAgentId,
                AssignedToUserId = targetAgentUserId,
                AssignedByUserId = supervisorId,
                AssignedAt = now,
                Notes = notes
            });

            db.TicketHistories.Add(new TicketHistory
            {
                TicketId = ticket.Id,
                UserId = supervisorId,
                ActionType = isReassignment ? TicketActionTypes.TicketReassigned : TicketActionTypes.TicketAssigned,
                OldValue = previousAgentName,
                NewValue = targetAgent.FullName,
                Details = notes,
                CreatedAt = now
            });

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            await tx.RollbackAsync(ct);
            _logger.LogWarning(ex, "Concurrency conflict assigning ticket {TicketId}", ticketId);
            return ServiceResult.Fail("ConcurrencyConflict");
        }

        // Notify assigned agent and ticket creator
        var actionLabel = isReassignment ? TicketActionTypes.TicketReassigned : TicketActionTypes.TicketAssigned;
        await _notificationService.CreateNotificationAsync(
            targetAgentUserId,
            ticket.Id,
            $"{ticket.TicketNumber}: {actionLabel}",
            $"{ticket.Title}" + (string.IsNullOrWhiteSpace(notes) ? "" : $" - {notes}"),
            ct);

        await _notificationService.CreateNotificationAsync(
            ticket.CreatedByUserId,
            ticket.Id,
            $"{ticket.TicketNumber}: {actionLabel}",
            targetAgent.FullName,
            ct);

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> ChangePriorityAsync(int ticketId, int newPriorityId, byte[] rowVersion, CancellationToken ct = default)
    {
        var principal = await _currentUser.GetPrincipalAsync();
        var userId = await _currentUser.GetUserIdAsync();
        if (string.IsNullOrEmpty(userId))
            return ServiceResult.Fail("Unauthorized");

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var ticket = await db.Tickets.Include(t => t.Priority).FirstOrDefaultAsync(t => t.Id == ticketId, ct);
        if (ticket is null)
            return ServiceResult.Fail("TicketNotFound");

        var auth = await _authorizationService.AuthorizeAsync(principal, ticket, TicketOperations.ChangePriority);
        if (!auth.Succeeded)
            return ServiceResult.Fail("AccessDenied");

        var newPriority = await db.TicketPriorities.AsNoTracking().FirstOrDefaultAsync(p => p.Id == newPriorityId && p.IsActive, ct);
        if (newPriority is null)
            return ServiceResult.Fail("InvalidPriority");

        if (ticket.PriorityId == newPriorityId)
            return ServiceResult.Ok();

        var oldName = ticket.Priority.Name;
        var now = DateTime.UtcNow;
        var (responseDue, resolutionDue) = await _slaService.CalculateDueDatesAsync(newPriorityId, ticket.CreatedAt, ct);

        db.Entry(ticket).Property(t => t.RowVersion).OriginalValue = rowVersion;
        ticket.PriorityId = newPriorityId;
        ticket.ResponseDueAt = responseDue;
        ticket.ResolutionDueAt = resolutionDue;
        ticket.UpdatedAt = now;

        db.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticket.Id,
            UserId = userId,
            ActionType = TicketActionTypes.PriorityChanged,
            OldValue = oldName,
            NewValue = newPriority.Name,
            CreatedAt = now
        });

        try
        {
            await db.SaveChangesAsync(ct);
            return ServiceResult.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail("ConcurrencyConflict");
        }
    }

    public async Task<ServiceResult> ChangeCategoryAsync(int ticketId, int newCategoryId, byte[] rowVersion, CancellationToken ct = default)
    {
        var principal = await _currentUser.GetPrincipalAsync();
        var userId = await _currentUser.GetUserIdAsync();
        if (string.IsNullOrEmpty(userId))
            return ServiceResult.Fail("Unauthorized");

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var ticket = await db.Tickets.Include(t => t.Category).FirstOrDefaultAsync(t => t.Id == ticketId, ct);
        if (ticket is null)
            return ServiceResult.Fail("TicketNotFound");

        var auth = await _authorizationService.AuthorizeAsync(principal, ticket, TicketOperations.UpdateStatus);
        if (!auth.Succeeded)
            return ServiceResult.Fail("AccessDenied");

        var newCategory = await db.TicketCategories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == newCategoryId && c.IsActive, ct);
        if (newCategory is null)
            return ServiceResult.Fail("InvalidCategory");

        if (ticket.CategoryId == newCategoryId)
            return ServiceResult.Ok();

        var oldName = ticket.Category.Name;
        var now = DateTime.UtcNow;

        db.Entry(ticket).Property(t => t.RowVersion).OriginalValue = rowVersion;
        ticket.CategoryId = newCategoryId;
        ticket.UpdatedAt = now;

        db.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticket.Id,
            UserId = userId,
            ActionType = TicketActionTypes.CategoryChanged,
            OldValue = oldName,
            NewValue = newCategory.Name,
            CreatedAt = now
        });

        try
        {
            await db.SaveChangesAsync(ct);
            return ServiceResult.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail("ConcurrencyConflict");
        }
    }

    public async Task<ServiceResult<int>> AddCommentAsync(int ticketId, string commentText, bool isInternal, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(commentText))
            return ServiceResult<int>.Fail("CommentRequired");

        var principal = await _currentUser.GetPrincipalAsync();
        var userId = await _currentUser.GetUserIdAsync();
        if (string.IsNullOrEmpty(userId))
            return ServiceResult<int>.Fail("Unauthorized");

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.Id == ticketId, ct);
        if (ticket is null)
            return ServiceResult<int>.Fail("TicketNotFound");

        var requirement = isInternal ? TicketOperations.AddInternalNote : TicketOperations.Comment;
        var auth = await _authorizationService.AuthorizeAsync(principal, ticket, requirement);
        if (!auth.Succeeded)
            return ServiceResult<int>.Fail("AccessDenied");

        var isSupportStaff = await _currentUser.IsSupportStaffAsync();
        var now = DateTime.UtcNow;

        var comment = new TicketComment
        {
            TicketId = ticketId,
            UserId = userId,
            CommentText = commentText.Trim(),
            IsInternal = isInternal && isSupportStaff,
            CreatedAt = now
        };

        db.TicketComments.Add(comment);
        ticket.UpdatedAt = now;

        // Track first response by support staff on non-internal replies
        if (isSupportStaff && !comment.IsInternal && !ticket.FirstResponseAt.HasValue && ticket.CreatedByUserId != userId)
        {
            ticket.FirstResponseAt = now;
        }

        db.TicketHistories.Add(new TicketHistory
        {
            TicketId = ticketId,
            UserId = userId,
            ActionType = TicketActionTypes.CommentAdded,
            Details = comment.IsInternal ? "Internal Note" : "Public Reply",
            CreatedAt = now
        });

        await db.SaveChangesAsync(ct);

        // Notify relevant party (never notify employee about internal notes)
        if (!comment.IsInternal && ticket.CreatedByUserId != userId)
        {
            await _notificationService.CreateNotificationAsync(
                ticket.CreatedByUserId,
                ticket.Id,
                $"{ticket.TicketNumber}: {TicketActionTypes.CommentAdded}",
                comment.CommentText.Length > 150 ? comment.CommentText[..150] + "..." : comment.CommentText,
                ct);
        }

        if (!string.IsNullOrEmpty(ticket.AssignedToUserId) && ticket.AssignedToUserId != userId)
        {
            await _notificationService.CreateNotificationAsync(
                ticket.AssignedToUserId,
                ticket.Id,
                $"{ticket.TicketNumber}: {TicketActionTypes.CommentAdded}",
                comment.CommentText.Length > 150 ? comment.CommentText[..150] + "..." : comment.CommentText,
                ct);
        }

        return ServiceResult<int>.Ok(comment.Id);
    }

    public async Task<List<TicketCategory>> GetActiveCategoriesAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.TicketCategories.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.SortOrder).ToListAsync(ct);
    }

    public async Task<List<TicketPriority>> GetActivePrioritiesAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.TicketPriorities.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.Level).ToListAsync(ct);
    }

    public async Task<List<TicketStatus>> GetStatusesAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.TicketStatuses.AsNoTracking().OrderBy(s => s.SortOrder).ToListAsync(ct);
    }

    public async Task<List<UserVm>> GetActiveSupportAgentsAsync(CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);

        var roleIds = await db.Roles
            .AsNoTracking()
            .Where(r => r.Name == AppRoles.SupportAgent || r.Name == AppRoles.ITSupervisor || r.Name == AppRoles.Admin)
            .Select(r => r.Id)
            .ToListAsync(ct);

        var agentIds = await db.UserRoles
            .AsNoTracking()
            .Where(ur => roleIds.Contains(ur.RoleId))
            .Select(ur => ur.UserId)
            .Distinct()
            .ToListAsync(ct);

        return await db.Users
            .AsNoTracking()
            .Where(u => u.IsActive && agentIds.Contains(u.Id))
            .OrderBy(u => u.FullName)
            .Select(u => new UserVm
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? "",
                UserName = u.UserName ?? "",
                IsActive = u.IsActive
            })
            .ToListAsync(ct);
    }
}
