using System.Threading.RateLimiting;

namespace Clinova.Extensions;

public static class RateLimitingRegistration
{
    // Ten account attempts per minute for each caller and endpoint.
    public static IServiceCollection AddAccountRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("AccountAttempts", context => RateLimitPartition.GetFixedWindowLimiter(
                (context.Connection.RemoteIpAddress?.ToString() ?? "unknown") + ":" +
                (context.GetEndpoint()?.DisplayName ?? "account"),
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
        });
}
