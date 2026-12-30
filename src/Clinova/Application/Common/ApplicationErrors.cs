namespace Clinova.Application.Common;

public static class ApplicationErrors
{
    // Only messages written by this application are shown to users; library errors may contain internal details.
    public static bool HasSafeMessage(this Exception exception) =>
        exception is ArgumentException or InvalidOperationException &&
        exception.Source == typeof(ApplicationErrors).Assembly.GetName().Name;
}
