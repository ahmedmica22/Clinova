using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class DeviceToken
{
    private DeviceToken() { }

    public DeviceToken(
        string userId,
        string token,
        string tokenHash,
        DevicePlatform platform,
        bool isActive,
        DateTimeOffset updatedAt)
    {
        UserId = userId;
        Token = token;
        TokenHash = tokenHash;
        Platform = platform;
        IsActive = isActive;
        UpdatedAt = updatedAt;
    }

    public int Id { get; private set; }
    public string UserId { get; private set; } = null!;
    public string Token { get; private set; } = null!;
    public string TokenHash { get; private set; } = null!;
    public DevicePlatform Platform { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
}
