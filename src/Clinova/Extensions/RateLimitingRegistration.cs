using System.Threading.RateLimiting;

namespace Clinova.Extensions;

public static class RateLimitingRegistration
{
    // Per minute: ten account attempts per address and endpoint.
    public static IServiceCollection AddClinovaRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("AccountAttempts", context => RateLimitPartition.GetFixedWindowLimiter(
                (context.Connection.RemoteIpAddress?.ToString() ?? "unknown") + ":" +
                (context.GetEndpoint()?.DisplayName ?? "account"),
                _ => TenPerMinute()));
        });

    private static FixedWindowRateLimiterOptions TenPerMinute() =>
        new() { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 };
}
