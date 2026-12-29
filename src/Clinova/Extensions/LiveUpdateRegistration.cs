using Clinova.Application.Interfaces;
using Clinova.Presentation.Hubs;
using Clinova.Presentation.LiveUpdates;
using Microsoft.AspNetCore.SignalR;

namespace Clinova.Extensions;

public static class LiveUpdateRegistration
{
    public static IServiceCollection AddLiveUpdates(this IServiceCollection services)
    {
        services.AddSignalR();
        services.AddSingleton<IUserIdProvider, AccountIdProvider>();
        services.AddSingleton<LiveFeed>();
        services.AddSingleton<ILiveUpdates, LiveUpdatePublisher>();
        return services;
    }
}
