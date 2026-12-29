using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Each user reads and marks only their own notifications.
public sealed class NotificationService(IClinovaDbContextFactory factory, TimeProvider clock)
{
    private const int PageSize = 20;

    public async Task<NotificationPage> ListAsync(ClaimsPrincipal actor, int page, CancellationToken ct)
    {
        if (page is < 1 or > 100000) throw new ArgumentException("Invalid page.");
        await using var db = await factory.CreateAsync(ct);
        var mine = Visible(db, await db.RequireUserAsync(actor, ct)).AsNoTracking();
        var total = await mine.CountAsync(ct);
        var unread = await mine.CountAsync(n => !n.IsRead, ct);
        var items = await mine.OrderByDescending(n => n.Id).Skip((page - 1) * PageSize).Take(PageSize)
            .Select(n => new NotificationView(n.Id, n.AppointmentId, n.NotificationType, n.Title, n.Message,
                n.IsRead, n.CreatedAt))
            .ToListAsync(ct);
        return new(items, total, unread, page, PageSize);
    }

    public async Task MarkReadAsync(ClaimsPrincipal actor, int id, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireUserAsync(actor, ct);
        var notification = await Visible(db, userId).SingleOrDefaultAsync(n => n.Id == id, ct)
            ?? throw new KeyNotFoundException();
        notification.MarkRead(clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
    }

    public async Task MarkAllReadAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireUserAsync(actor, ct);
        foreach (var notification in await Visible(db, userId).Where(n => !n.IsRead).ToListAsync(ct))
            notification.MarkRead(clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
    }

    // A scheduled reminder appears only once it has been processed.
    private static IQueryable<Notification> Visible(IClinovaDbContext db, string userId) =>
        db.Notifications.Where(n => n.UserId == userId &&
            (n.ScheduledAt == null || n.DeliveryStatus != DeliveryStatus.Pending || n.AttemptCount > 0));
}
