using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

// An in-app message that may also be pushed to the user's devices, now or at a scheduled time.
public sealed class Notification
{
    public const int MaxAttempts = 5;

    private Notification() { }

    public Notification(string userId, int? appointmentId, NotificationType type, string title, string message,
        DateTimeOffset createdAt, DateTimeOffset? scheduledAt = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        UserId = userId;
        AppointmentId = appointmentId;
        NotificationType = type;
        Title = title;
        Message = message;
        CreatedAt = createdAt;
        ScheduledAt = scheduledAt;
        DeliveryStatus = DeliveryStatus.Pending;
    }

    public int Id { get; private set; }
    public string UserId { get; private set; } = null!;
    public int? AppointmentId { get; private set; }
    public string Title { get; private set; } = null!;
    public string Message { get; private set; } = null!;
    public NotificationType NotificationType { get; private set; }
    public bool IsRead { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }
    public DateTimeOffset? ScheduledAt { get; private set; }
    public DeliveryStatus DeliveryStatus { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTimeOffset? NextAttemptAt { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }

    public void MarkRead(DateTimeOffset at)
    {
        if (IsRead) return;
        IsRead = true;
        ReadAt = at;
    }

    public void MarkSent(DateTimeOffset at)
    {
        DeliveryStatus = DeliveryStatus.Sent;
        SentAt = at;
        NextAttemptAt = null;
    }

    // The user has no device to push to; the message stays available in the app.
    public void SkipPush()
    {
        DeliveryStatus = DeliveryStatus.NotRequired;
        NextAttemptAt = null;
    }

    // Waits longer after each failure and gives up after the last attempt.
    public void RecordFailure(DateTimeOffset at)
    {
        AttemptCount++;
        var exhausted = AttemptCount >= MaxAttempts;
        DeliveryStatus = exhausted ? DeliveryStatus.Failed : DeliveryStatus.Pending;
        NextAttemptAt = exhausted ? null : at.AddMinutes(Math.Pow(3, AttemptCount - 1));
    }
}
