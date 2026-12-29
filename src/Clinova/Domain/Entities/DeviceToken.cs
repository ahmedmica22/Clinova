using System.Security.Cryptography;
using System.Text;
using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

// A mobile device that can receive pushes. One row per device token.
public sealed class DeviceToken
{
    private DeviceToken() { }

    public DeviceToken(string userId, string token, DevicePlatform platform, DateTimeOffset at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        Token = token;
        TokenHash = Hash(token);
        AssignTo(userId, platform, at);
    }

    public int Id { get; private set; }
    public string UserId { get; private set; } = null!;
    public string Token { get; private set; } = null!;
    public string TokenHash { get; private set; } = null!;
    public DevicePlatform Platform { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    // The last account signed in on a device is the one that receives its pushes.
    public void AssignTo(string userId, DevicePlatform platform, DateTimeOffset at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);
        if (!Enum.IsDefined(platform)) throw new ArgumentException("Unknown device platform.");
        UserId = userId;
        Platform = platform;
        IsActive = true;
        UpdatedAt = at;
    }

    public void Deactivate(DateTimeOffset at)
    {
        IsActive = false;
        UpdatedAt = at;
    }
}
