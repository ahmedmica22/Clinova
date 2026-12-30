using System.Text.RegularExpressions;

namespace Clinova.Application.Common;

public enum QuestionKind
{
    Public,
    Personal,
    Medical,
    Sensitive
}

// Decides on this server, before any provider is called, what may leave it. Keyword checks cannot
// catch everything, so a real provider must still be used with synthetic data only.
public static partial class AssistantPolicy
{
    private static readonly HashSet<string> MedicalArabic =
    [
        "الم", "وجع", "بيوجعني", "تعبان", "تعبانه", "حراره", "سخونيه", "كحه", "صداع", "دوخه", "ترجيع",
        "قيء", "اسهال", "امساك", "نزيف", "ورم", "طفح", "حساسيه", "التهاب", "دواء", "ادويه", "علاج",
        "جرعه", "تشخيص", "اعراض", "مرض", "حامل", "ضغطي", "سكري", "تحاليل", "اشعه"
    ];

    public static QuestionKind Classify(string text)
    {
        if (Email().IsMatch(text) || LongNumber().IsMatch(text)) return QuestionKind.Sensitive;
        if (MedicalEnglish().IsMatch(text) || Words(text).Any(MedicalArabic.Contains)) return QuestionKind.Medical;
        return PersonalEnglish().IsMatch(text) || Words(text).Any(word => word is "مواعيدي" or "موعدي" or
            "ميعادي" or "حجزي" or "حجوزاتي") ? QuestionKind.Personal : QuestionKind.Public;
    }

    // Unifies common Arabic spellings and also offers each word without "و" and "ال".
    private static IEnumerable<string> Words(string text)
    {
        var normalized = text.Replace('أ', 'ا').Replace('إ', 'ا').Replace('آ', 'ا').Replace('ة', 'ه');
        foreach (var word in NotLetters().Split(normalized))
        {
            yield return word;
            var bare = word.StartsWith('و') ? word[1..] : word;
            if (bare.StartsWith("ال", StringComparison.Ordinal)) bare = bare[2..];
            if (bare != word) yield return bare;
        }
    }

    [GeneratedRegex(@"[^\s@]+@[^\s@]+\.[^\s@]+")]
    private static partial Regex Email();

    // Phone, national ID and card numbers, with or without separators.
    [GeneratedRegex(@"(\d[\s\-]?){9,}")]
    private static partial Regex LongNumber();

    [GeneratedRegex(@"\b(symptom|pain|hurt|ache|headache|fever|cough|nausea|vomit|diarr|bleed|swell|rash|allerg|" +
        @"infect|medic(ine|ation)|drug|dos(e|age)|diagnos|treatment|pregnan|disease|blood)", RegexOptions.IgnoreCase)]
    private static partial Regex MedicalEnglish();

    [GeneratedRegex(@"\bmy\s+(next\s+)?(appointment|booking|visit)", RegexOptions.IgnoreCase)]
    private static partial Regex PersonalEnglish();

    [GeneratedRegex(@"[^\p{L}]+")]
    private static partial Regex NotLetters();
}
