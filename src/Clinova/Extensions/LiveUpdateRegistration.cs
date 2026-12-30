using Clinova.Application.Interfaces;
using Clinova.Presentation.LiveUpdates;

namespace Clinova.Extensions;

public static class LiveUpdateRegistration
{
    public static IServiceCollection AddLiveUpdates(this IServiceCollection services)
    {
        services.AddSingleton<LiveFeed>();
        services.AddSingleton<ILiveUpdates>(provider => provider.GetRequiredService<LiveFeed>());
        return services;
    }
}
