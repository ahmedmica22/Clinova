using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class Review
{
    private Review() { }

    public Review(
        int appointmentId,
        int rating,
        string? comment,
        bool isVisible,
        DateTimeOffset createdAt,
        DateTimeOffset? updatedAt)
    {
        if (rating is < 1 or > 5) throw new ArgumentOutOfRangeException(nameof(rating));
        AppointmentId = appointmentId;
        Rating = rating;
        Comment = comment;
        IsVisible = isVisible;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public int Id { get; private set; }
    public int AppointmentId { get; private set; }
    public int Rating { get; private set; }
    public string? Comment { get; private set; }
    public bool IsVisible { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }
}
