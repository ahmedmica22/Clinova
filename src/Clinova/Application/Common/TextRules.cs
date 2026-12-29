namespace Clinova.Application.Common;

internal static class TextRules
{
    public const int LongText = 4000;
    public const int ShortText = 450;

    public static void Require(string? value, int limit)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > limit)
            throw new ArgumentException("A required field is missing or too long.");
    }

    public static void Limit(int limit, params string?[] values)
    {
        if (values.Any(v => v?.Length > limit)) throw new ArgumentException("A field is too long.");
    }
}
