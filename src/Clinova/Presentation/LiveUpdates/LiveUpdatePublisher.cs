using Clinova.Application.Interfaces;
using Clinova.Presentation.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace Clinova.Presentation.LiveUpdates;

// Mobile patients are reached through the hub, management screens through the in-process feed.
public sealed class LiveUpdatePublisher(IHubContext<PatientHub> hub, LiveFeed feed) : ILiveUpdates
{
    private const string Method = "changed";

    public Task ToUsersAsync(IReadOnlyCollection<string> userIds, LiveUpdate update)
    {
        feed.Publish(userIds, update);
        return hub.Clients.Users(userIds).SendAsync(Method, update);
    }

    public Task ToAllPatientsAsync(LiveUpdate update) => hub.Clients.All.SendAsync(Method, update);
}
