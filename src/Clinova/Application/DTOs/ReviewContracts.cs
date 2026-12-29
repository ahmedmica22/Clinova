namespace Clinova.Application.DTOs;

public sealed record ReviewInput(int Rating, string? Comment);

public sealed record PublicReviewView(int Rating, string? Comment, DateTimeOffset CreatedAt);

public sealed record ModerationReviewView(int Id, int DoctorId, string Doctor, int Rating, string? Comment,
    bool IsVisible, DateTimeOffset CreatedAt);
