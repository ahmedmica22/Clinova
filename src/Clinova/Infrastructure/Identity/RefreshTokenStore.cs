using Clinova.Application.Common;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;

namespace Clinova.Infrastructure.Identity;

// One refresh session per patient: issuing a token retires the previous one.
// Only a hash is stored, in AspNetUserTokens.
public sealed class RefreshTokenStore(UserManager<ApplicationUser> users, TimeProvider clock)
{
    private const string TokenProvider = "Clinova";
    private const string TokenName = "RefreshToken";
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    public async Task<string?> IssueAsync(ApplicationUser user)
    {
        var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var expires = clock.GetUtcNow().Add(Lifetime).ToUnixTimeSeconds();
        // The user's concurrency stamp makes a simultaneous second use fail.
        var result = await users.SetAuthenticationTokenAsync(user, TokenProvider, TokenName,
            $"{Hash(secret)}|{expires}|{user.SecurityStamp}");
        return result.Succeeded ? $"{user.Id}.{secret}" : null;
    }

    // Returns the patient the token belongs to, or null when it is no longer usable.
    public async Task<ApplicationUser?> RedeemAsync(string refreshToken)
    {
        var parts = refreshToken.Split('.');
        if (parts.Length != 2) return null;
        var user = await users.FindByIdAsync(parts[0]);
        if (user is null || !user.IsActive || !await users.IsInRoleAsync(user, Roles.Patient)) return null;
        var stored = (await users.GetAuthenticationTokenAsync(user, TokenProvider, TokenName))?.Split('|');
        // A password change or suspension rotates the security stamp and ends the session.
        if (stored is not { Length: 3 } || !Matches(stored[0], parts[1]) ||
            !long.TryParse(stored[1], out var expires) || expires < clock.GetUtcNow().ToUnixTimeSeconds() ||
            stored[2] != user.SecurityStamp) return null;
        return user;
    }

    public Task RevokeAsync(ApplicationUser user) =>
        users.RemoveAuthenticationTokenAsync(user, TokenProvider, TokenName);

    private static bool Matches(string storedHash, string secret) => CryptographicOperations.FixedTimeEquals(
        Encoding.ASCII.GetBytes(storedHash), Encoding.ASCII.GetBytes(Hash(secret)));

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
