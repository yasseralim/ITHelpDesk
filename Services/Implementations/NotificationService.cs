using IThelp.Data;
using IThelp.Models.Constants;
using IThelp.Models.Notifications;
using IThelp.Services.Interfaces;
using IThelp.Services.Security;
using IThelp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace IThelp.Services.Implementations;

public class NotificationService : INotificationService
{
    private readonly IDbContextFactory<ApplicationDbContext> _dbFactory;
    private readonly ICurrentUserService _currentUser;

    public NotificationService(
        IDbContextFactory<ApplicationDbContext> dbFactory,
        ICurrentUserService currentUser)
    {
        _dbFactory = dbFactory;
        _currentUser = currentUser;
    }

    public async Task CreateNotificationAsync(string userId, int? ticketId, string title, string message, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(userId)) return;

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        db.Notifications.Add(new Notification
        {
            UserId = userId,
            TicketId = ticketId,
            Title = title.Length > 200 ? title[..200] : title,
            Message = message.Length > 1000 ? message[..1000] : message,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task NotifySupervisorsAsync(int ticketId, string title, string message, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);

        var supervisorRoleIds = await db.Roles
            .AsNoTracking()
            .Where(r => r.Name == AppRoles.ITSupervisor || r.Name == AppRoles.Admin)
            .Select(r => r.Id)
            .ToListAsync(ct);

        var supervisorUserIds = await db.UserRoles
            .AsNoTracking()
            .Where(ur => supervisorRoleIds.Contains(ur.RoleId))
            .Join(db.Users.AsNoTracking().Where(u => u.IsActive),
                  ur => ur.UserId,
                  u => u.Id,
                  (ur, u) => u.Id)
            .Distinct()
            .ToListAsync(ct);

        var now = DateTime.UtcNow;
        foreach (var uid in supervisorUserIds)
        {
            db.Notifications.Add(new Notification
            {
                UserId = uid,
                TicketId = ticketId,
                Title = title.Length > 200 ? title[..200] : title,
                Message = message.Length > 1000 ? message[..1000] : message,
                IsRead = false,
                CreatedAt = now
            });
        }

        if (supervisorUserIds.Count > 0)
        {
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task<List<NotificationVm>> GetMyNotificationsAsync(bool unreadOnly = false, int take = 20, CancellationToken ct = default)
    {
        var userId = await _currentUser.GetUserIdAsync();
        if (string.IsNullOrEmpty(userId)) return new();

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var query = db.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId);

        if (unreadOnly)
            query = query.Where(n => !n.IsRead);

        return await query
            .OrderByDescending(n => n.CreatedAt)
            .Take(take)
            .Select(n => new NotificationVm
            {
                Id = n.Id,
                TicketId = n.TicketId,
                TicketNumber = n.Ticket != null ? n.Ticket.TicketNumber : null,
                Title = n.Title,
                Message = n.Message,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt
            })
            .ToListAsync(ct);
    }

    public async Task<int> GetUnreadCountAsync(CancellationToken ct = default)
    {
        var userId = await _currentUser.GetUserIdAsync();
        if (string.IsNullOrEmpty(userId)) return 0;

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.Notifications
            .AsNoTracking()
            .CountAsync(n => n.UserId == userId && !n.IsRead, ct);
    }

    public async Task MarkAsReadAsync(int notificationId, CancellationToken ct = default)
    {
        var userId = await _currentUser.GetUserIdAsync();
        if (string.IsNullOrEmpty(userId)) return;

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var notification = await db.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId, ct);

        if (notification is not null && !notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task MarkAllAsReadAsync(CancellationToken ct = default)
    {
        var userId = await _currentUser.GetUserIdAsync();
        if (string.IsNullOrEmpty(userId)) return;

        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var now = DateTime.UtcNow;
        await db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s
                .SetProperty(n => n.IsRead, true)
                .SetProperty(n => n.ReadAt, now), ct);
    }
}
