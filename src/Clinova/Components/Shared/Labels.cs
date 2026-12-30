using System.Globalization;
using System.Text.RegularExpressions;
using Clinova.Domain;
using Clinova.Domain.Enums;
using Microsoft.Extensions.Localization;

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

    // Twelve-hour clock with AM/PM in the screen's language; the non-breaking space keeps them together.
    public static string Time(TimeOnly time) => time.ToString("h:mm\u00a0tt", CultureInfo.CurrentCulture);

    // A stored instant as the clinic's own date and time.
    public static string Moment(DateTimeOffset instant)
    {
        var local = ClinicTime.LocalDateTime(instant);
        return $"{Date(DateOnly.FromDateTime(local))} {Time(TimeOnly.FromDateTime(local))}";
    }

    public static PillTone ToneOf(AppointmentStatus status) => status switch
    {
        AppointmentStatus.Confirmed => PillTone.Info,
        AppointmentStatus.CheckedIn => PillTone.Warning,
        AppointmentStatus.InConsultation => PillTone.Primary,
        AppointmentStatus.Completed => PillTone.Success,
        AppointmentStatus.Cancelled => PillTone.Neutral,
        _ => PillTone.Danger
    };

    [GeneratedRegex("(?<!^)(?=[A-Z])")]
    private static partial Regex WordBoundary();
}
