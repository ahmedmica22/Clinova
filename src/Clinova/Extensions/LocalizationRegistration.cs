using Microsoft.AspNetCore.Localization;

namespace Clinova.Extensions;

public static class LocalizationRegistration
{
    public const string Arabic = "ar-EG";
    public const string English = "en";

    public static IServiceCollection AddClinovaLocalization(this IServiceCollection services) =>
        services.AddLocalization(options => options.ResourcesPath = "Resources");

    // Screens follow the cookie chosen on them; the API follows the Accept-Language of the mobile app.
    public static IApplicationBuilder UseClinovaLocalization(this IApplicationBuilder app)
    {
        var options = new RequestLocalizationOptions().SetDefaultCulture(English)
            .AddSupportedCultures(English, Arabic).AddSupportedUICultures(English, Arabic);
        options.RequestCultureProviders =
        [
            new CookieRequestCultureProvider(),
            new CustomRequestCultureProvider(context => Task.FromResult(ApiLanguage(context.Request)))
        ];
        return app.UseRequestLocalization(options);
    }

    private static ProviderCultureResult? ApiLanguage(HttpRequest request) =>
        request.Path.StartsWithSegments("/api") &&
        request.Headers.AcceptLanguage.ToString().StartsWith("ar", StringComparison.OrdinalIgnoreCase)
            ? new ProviderCultureResult(Arabic)
            : null;
}
