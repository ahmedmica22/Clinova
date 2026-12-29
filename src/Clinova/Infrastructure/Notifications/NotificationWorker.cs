using Clinova.Application.Services;

namespace Clinova.Infrastructure.Notifications;

// Due times and retry state live in the database, so a restart loses nothing.
public sealed class NotificationWorker(IServiceScopeFactory scopes, IConfiguration configuration,
    ILogger<NotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var seconds = Math.Max(1, configuration.GetValue("Notifications:PollSeconds", 15));
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(seconds));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<NotificationDelivery>().DeliverDueAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Notification delivery failed; it will be tried again.");
            }
        }
    }
}
