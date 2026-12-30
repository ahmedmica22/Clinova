using Clinova.Application.Interfaces;
using Clinova.Application.Services;
using Clinova.Infrastructure.Assistant;

namespace Clinova.Extensions;

public static class AssistantRegistration
{
    // The offline model is the default. Gemini is used only when it is configured on purpose.
    public static IServiceCollection AddAssistant(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<AssistantService>();
        services.AddScoped<AssistantToolbox>();
        services.AddScoped<ConversationService>();
        if (configuration["Assistant:Provider"] != "Gemini")
            return services.AddSingleton<IAssistantModel, FakeAssistantModel>();

        var gemini = configuration.GetSection("Assistant:Gemini");
        if (string.IsNullOrWhiteSpace(gemini["ApiKey"]))
            throw new InvalidOperationException("Set Assistant:Gemini:ApiKey in user secrets.");
        services.Configure<GeminiOptions>(gemini);
        services.AddHttpClient<IAssistantModel, GeminiAssistantModel>(client =>
        {
            client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/");
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        return services;
    }
}
