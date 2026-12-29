using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

// A patient's rating of one completed visit.
public sealed class Review
{
    public const int CommentLimit = 1000;

    private Review() { }

    public Review(Appointment appointment, int rating, string? comment, DateTimeOffset createdAt)
    {
        if (appointment.Status != AppointmentStatus.Completed)
            throw new InvalidOperationException("Only a completed visit can be reviewed.");
        if (rating is < 1 or > 5) throw new ArgumentOutOfRangeException(nameof(rating));
        if (comment?.Length > CommentLimit) throw new ArgumentException("The comment is too long.");
        AppointmentId = appointment.Id;
        Rating = rating;
        Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        IsVisible = true;
        CreatedAt = createdAt;
    }

    public int Id { get; private set; }
    public int AppointmentId { get; private set; }
    public int Rating { get; private set; }
    public string? Comment { get; private set; }
    public bool IsVisible { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    // Moderation hides a review from the public and from the average.
    public void SetVisibility(bool visible, DateTimeOffset at)
    {
        IsVisible = visible;
        UpdatedAt = at;
    }
}
