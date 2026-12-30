using Clinova.Application.Common;
using System.Threading.RateLimiting;

namespace Clinova.Extensions;

public static class RateLimitingRegistration
{
    // Per minute: ten account attempts per address and endpoint, and ten assistant questions per patient.
    public static IServiceCollection AddClinovaRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("AccountAttempts", context => RateLimitPartition.GetFixedWindowLimiter(
                (context.Connection.RemoteIpAddress?.ToString() ?? "unknown") + ":" +
                (context.GetEndpoint()?.DisplayName ?? "account"),
                _ => TenPerMinute()));
            options.AddPolicy("Assistant", context => RateLimitPartition.GetFixedWindowLimiter(
                context.User.UserId() ?? "unknown", _ => TenPerMinute()));
        });

    private static FixedWindowRateLimiterOptions TenPerMinute() =>
        new() { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 };
}
