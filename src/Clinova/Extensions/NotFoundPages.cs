using Microsoft.AspNetCore.Diagnostics;

namespace Clinova.Extensions;

public static class NotFoundPages
{
    // Unknown pages show the not-found screen; API and hub callers keep their plain status.
    public static IApplicationBuilder UseNotFoundPages(this IApplicationBuilder app)
    {
        app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
        return app.Use(async (context, next) =>
        {
            await next(context);
            var path = context.Request.Path;
            if (context.Response.StatusCode == StatusCodes.Status404NotFound &&
                !path.StartsWithSegments("/api") && !path.StartsWithSegments("/hubs")) return;
            if (context.Features.Get<IStatusCodePagesFeature>() is { } statusPages) statusPages.Enabled = false;
        });
    }
}
