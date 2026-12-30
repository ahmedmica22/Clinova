namespace Clinova.Application.Common;

internal static class Paging
{
    // Page numbers start at 1; the upper bound keeps the skip arithmetic safe.
    public static void RequireValidPage(int page)
    {
        if (page is < 1 or > 100000) throw new ArgumentException("Invalid page.");
    }
}
