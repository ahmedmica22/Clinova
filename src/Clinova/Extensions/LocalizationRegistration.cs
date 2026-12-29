using Microsoft.AspNetCore.Localization;

namespace Clinova.Extensions;

public static class LocalizationRegistration
{
    public const string Arabic = "ar-EG";
    public const string English = "en";

    public static IServiceCollection AddClinovaLocalization(this IServiceCollection services) =>
        services.AddLocalization(options => options.ResourcesPath = "Resources");

    // Only the cookie chosen on screen changes the language, so API requests are not affected.
    public static IApplicationBuilder UseClinovaLocalization(this IApplicationBuilder app)
    {
        var options = new RequestLocalizationOptions().SetDefaultCulture(English)
            .AddSupportedCultures(English, Arabic).AddSupportedUICultures(English, Arabic);
        options.RequestCultureProviders = [new CookieRequestCultureProvider()];
        return app.UseRequestLocalization(options);
    }
}
