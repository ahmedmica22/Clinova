using Clinova.Application.Interfaces;

namespace Clinova.Presentation.LiveUpdates;

// In-process updates for the Blazor screens, which run on this server and need no hub connection.
public sealed class LiveFeed(ILogger<LiveFeed> logger)
{
    public event Action<IReadOnlyCollection<string>, LiveUpdate>? Published;

    public void Publish(IReadOnlyCollection<string> userIds, LiveUpdate update)
    {
        foreach (var handler in Published?.GetInvocationList() ?? [])
        {
            try { ((Action<IReadOnlyCollection<string>, LiveUpdate>)handler)(userIds, update); }
            catch (Exception exception) { logger.LogWarning(exception, "A screen could not refresh."); }
        }
    }
}
