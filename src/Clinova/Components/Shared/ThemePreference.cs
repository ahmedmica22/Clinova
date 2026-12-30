namespace Clinova.Components.Shared;

// The light or dark choice, kept in a cookie so the server renders it from the first paint.
public static class ThemePreference
{
    private const string CookieName = "clinova-theme";

    // theme.js writes the same cookie when the choice changes.
    public static bool IsDark(HttpContext context) => context.Request.Cookies[CookieName] == "dark";
}
