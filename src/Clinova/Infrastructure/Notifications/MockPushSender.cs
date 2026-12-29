using Clinova.Application.Interfaces;

namespace Clinova.Infrastructure.Notifications;

// Stands in for FCM until test credentials exist. Tokens starting with "mock-fail" simulate an outage.
public sealed class MockPushSender(ILogger<MockPushSender> logger) : IPushSender
{
    public Task SendAsync(string deviceToken, string title, string message, CancellationToken cancellationToken)
    {
        if (deviceToken.StartsWith("mock-fail", StringComparison.Ordinal))
            throw new InvalidOperationException("Simulated push outage.");
        logger.LogInformation("Simulated push: {Title}", title);
        return Task.CompletedTask;
    }
}
