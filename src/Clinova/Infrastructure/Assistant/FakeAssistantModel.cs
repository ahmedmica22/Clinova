using System.Text.RegularExpressions;
using Clinova.Application.Interfaces;

namespace Clinova.Infrastructure.Assistant;

// Offline stand-in that picks a tool from keywords. No text leaves the server.
public sealed partial class FakeAssistantModel : IAssistantModel
{
    private static readonly Dictionary<string, string> ArabicSpecialties = new()
    {
        ["جلدية"] = "Dermatology",
        ["ممارس عام"] = "General Practice"
    };

    public Task<AssistantChoice?> ChooseAsync(string question, IReadOnlyList<string> specialties,
        CancellationToken ct) => Task.FromResult<AssistantChoice?>(Choose(question, specialties));

    private static AssistantChoice Choose(string question, IReadOnlyList<string> specialties)
    {
        var specialty = specialties.FirstOrDefault(name => Mentions(question, name)) ??
            ArabicSpecialties.FirstOrDefault(pair => Mentions(question, pair.Key)).Value;
        if (specialty is not null || Mentions(question, "doctor", "دكتور", "طبيب", "أطباء"))
            return new(AssistantTool.SearchDoctors, specialty, MaxFee: FeeLimit(question),
                Sort: Mentions(question, "best", "rated", "أفضل", "احسن") ? "rating" : null);
        if (Mentions(question, "specialt", "تخصص")) return new(AssistantTool.ListSpecialties);
        return Mentions(question, "clinic", "عياد") ? new(AssistantTool.ListClinics) : new(AssistantTool.Help);
    }

    private static bool Mentions(string question, params string[] words) =>
        words.Any(word => question.Contains(word, StringComparison.OrdinalIgnoreCase));

    private static decimal? FeeLimit(string question) =>
        Limit().Match(question) is { Success: true } match && decimal.TryParse(match.Groups[2].Value, out var fee)
            ? fee
            : null;

    [GeneratedRegex(@"(under|below|less than|أقل من|اقل من|تحت)\s*(\d{1,6})", RegexOptions.IgnoreCase)]
    private static partial Regex Limit();
}
