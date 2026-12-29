using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Clinova.Application.Services;

// Pushes due notifications and retries failures. Run by a background worker.
public sealed class NotificationDelivery(IClinovaDbContextFactory factory, IPushSender push, LiveAnnouncer live,
    TimeProvider clock, ILogger<NotificationDelivery> logger)
{
    private const int BatchSize = 50;

    public async Task DeliverDueAsync(CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var now = clock.GetUtcNow();
        var due = await db.Notifications
            .Where(n => n.DeliveryStatus == DeliveryStatus.Pending &&
                (n.ScheduledAt == null || n.ScheduledAt <= now) &&
                (n.NextAttemptAt == null || n.NextAttemptAt <= now))
            .OrderBy(n => n.Id).Take(BatchSize).ToListAsync(ct);
        foreach (var notification in due)
        {
            if (await IsObsoleteReminderAsync(db, notification, ct)) db.Notifications.Remove(notification);
            else await DeliverAsync(db, notification, ct);
            // Saved one by one so a later failure does not send earlier messages again.
            await db.SaveChangesAsync(ct);
            if (notification.ScheduledAt is not null) await live.NotificationAsync(notification.UserId);
        }
    }

    // A cancelled, rescheduled or already attended visit needs no reminder.
    private static async Task<bool> IsObsoleteReminderAsync(IClinovaDbContext db, Notification notification,
        CancellationToken ct) =>
        notification.NotificationType == NotificationType.AppointmentReminder &&
        !await db.Appointments.AnyAsync(a => a.Id == notification.AppointmentId &&
            a.Status == AppointmentStatus.Confirmed, ct);

    private async Task DeliverAsync(IClinovaDbContext db, Notification notification, CancellationToken ct)
    {
        var tokens = await (from device in db.DeviceTokens
            join user in db.UserAccounts on device.UserId equals user.Id
            where device.UserId == notification.UserId && device.IsActive && user.IsActive
            select device.Token).ToListAsync(ct);
        if (tokens.Count == 0)
        {
            notification.SkipPush();
            return;
        }
        try
        {
            foreach (var token in tokens)
                await push.SendAsync(token, notification.Title, notification.Message, ct);
            notification.MarkSent(clock.GetUtcNow());
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Push for notification {Id} failed.", notification.Id);
            notification.RecordFailure(clock.GetUtcNow());
        }
    }
}
