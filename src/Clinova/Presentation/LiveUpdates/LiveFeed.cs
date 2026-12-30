using Clinova.Application.Interfaces;

namespace Clinova.Presentation.LiveUpdates;

// In-process updates for the management screens, which run on this server.
public sealed class LiveFeed(ILogger<LiveFeed> logger) : ILiveUpdates
{
    public event Action<IReadOnlyCollection<string>, LiveUpdate>? Published;

    public Task ToUsersAsync(IReadOnlyCollection<string> userIds, LiveUpdate update)
    {
        foreach (var handler in Published?.GetInvocationList() ?? [])
        {
            try { ((Action<IReadOnlyCollection<string>, LiveUpdate>)handler)(userIds, update); }
            catch (Exception exception) { logger.LogWarning(exception, "A screen could not refresh."); }
        }
        return Task.CompletedTask;
    }
}
