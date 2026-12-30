namespace Clinova.Extensions;

public static class SecurityHeaders
{
    // Browsers must not guess content types or send full addresses to other sites.
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            context.Response.Headers.XContentTypeOptions = "nosniff";
            context.Response.Headers["Referrer-Policy"] = "same-origin";
            return next(context);
        });
}
