using System.Globalization;
using System.Text.RegularExpressions;
using Clinova.Domain.Enums;
using Microsoft.Extensions.Localization;
using MudBlazor;

namespace Clinova.Components.Shared;

// How values appear on screen, in one place.
public static partial class Labels
{
    // "CheckedIn" is shown, and translated, as "Checked in".
    public static string Of(this IStringLocalizer<SharedText> text, Enum value)
    {
        var words = WordBoundary().Replace(value.ToString(), " ");
        return text[words[0] + words[1..].ToLowerInvariant()];
    }

    public static string Money(this IStringLocalizer<SharedText> text, decimal amount) =>
        $"{amount.ToString("0.##", CultureInfo.InvariantCulture)} {text["EGP"]}";

    public static string Day(this IStringLocalizer<SharedText> text, DayOfWeek day) => text[day.ToString()];

    public static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static string Time(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

    public static Color ColorOf(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Confirmed => Color.Info,
        AppointmentStatus.CheckedIn => Color.Warning,
        AppointmentStatus.InConsultation => Color.Primary,
        AppointmentStatus.Completed => Color.Success,
        AppointmentStatus.Cancelled => Color.Default,
        _ => Color.Error
    };

    [GeneratedRegex("(?<!^)(?=[A-Z])")]
    private static partial Regex WordBoundary();
}
