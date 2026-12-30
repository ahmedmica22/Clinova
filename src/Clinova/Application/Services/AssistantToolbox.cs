using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Microsoft.Extensions.Localization;

namespace Clinova.Application.Services;

// Runs the chosen public lookup and words the answer from system data only.
public sealed class AssistantToolbox(DoctorSearchService search, IStringLocalizer<SharedText> text)
{
    private const int ShownDoctors = 5;

    private const string Guide = "Ask me for doctors, specialties or clinics. Book from the Doctors tab, " +
        "change or cancel from Appointments (at least two hours before a fixed time), and find " +
        "prescriptions in Records.";

    public async Task<(string Answer, IReadOnlyList<DoctorResult> Doctors)> RunAsync(AssistantChoice choice,
        CancellationToken ct) => choice.Tool switch
    {
        AssistantTool.SearchDoctors => await DoctorsAsync(choice, ct),
        AssistantTool.ListSpecialties => (Names("Available specialties:", await search.GetSpecialtiesAsync(ct)), []),
        AssistantTool.ListClinics => (Names("Our clinics:", await search.GetClinicsAsync(ct)), []),
        _ => (text[Guide], [])
    };

    // Arguments come from a model, so each one is checked before it reaches the search.
    private async Task<(string, IReadOnlyList<DoctorResult>)> DoctorsAsync(AssistantChoice choice,
        CancellationToken ct)
    {
        var specialties = await search.GetSpecialtiesAsync(ct);
        var specialty = specialties.FirstOrDefault(s =>
            string.Equals(s.Name, choice.Specialty, StringComparison.OrdinalIgnoreCase));
        var sort = choice.Sort is "rating" or "availability" ? choice.Sort : "fee";
        var page = await search.SearchAsync(new DoctorSearch(Short(choice.Name), specialty?.Id, null,
            Short(choice.Area), null, choice.MaxFee is >= 0 ? choice.MaxFee : null, null, false, sort, 1,
            ShownDoctors), ct);
        if (page.Items.Count == 0) return (text["No doctor matches that. Try another specialty or area."], []);
        var lines = page.Items.Select(d =>
            $"• {d.Name} — {d.Specialty}, {d.Clinic} ({d.Area}), {d.ConsultationFee:0.##} {text["EGP"]}");
        return ($"{text["Doctors found:"]}\n{string.Join('\n', lines)}", page.Items);
    }

    private static string? Short(string? value) => value?.Length > 100 ? value[..100] : value;

    private string Names(string heading, IReadOnlyList<ClinicOption> items) =>
        $"{text[heading]}\n{string.Join('\n', items.Select(item => $"• {item.Name}"))}";
}
