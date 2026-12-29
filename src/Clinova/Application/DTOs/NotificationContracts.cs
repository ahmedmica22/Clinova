using Clinova.Domain.Enums;

namespace Clinova.Application.DTOs;

public sealed record NotificationView(int Id, int? AppointmentId, NotificationType Type, string Title,
    string Message, bool IsRead, DateTimeOffset CreatedAt);

public sealed record NotificationPage(IReadOnlyList<NotificationView> Items, int Total, int Unread, int Page,
    int PageSize);

public sealed record DeviceInput(string Token, DevicePlatform Platform);

public sealed record DeviceRemovalInput(string Token);
