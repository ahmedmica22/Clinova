using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class Notification
{
    private Notification() { }

    public Notification(
        string userId,
        int? appointmentId,
        string title,
        string message,
        NotificationType notificationType,
        bool isRead,
        DateTimeOffset createdAt,
        DateTimeOffset? readAt,
        DateTimeOffset? scheduledAt,
        DeliveryStatus deliveryStatus,
        int attemptCount,
        DateTimeOffset? nextAttemptAt,
        DateTimeOffset? sentAt)
    {
        UserId = userId;
        AppointmentId = appointmentId;
        Title = title;
        Message = message;
        NotificationType = notificationType;
        IsRead = isRead;
        CreatedAt = createdAt;
        ReadAt = readAt;
        ScheduledAt = scheduledAt;
        DeliveryStatus = deliveryStatus;
        AttemptCount = attemptCount;
        NextAttemptAt = nextAttemptAt;
        SentAt = sentAt;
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
}
