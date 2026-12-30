namespace Clinova.Application.Interfaces;

public enum AssistantTool
{
    Help,
    SearchDoctors,
    ListSpecialties,
    ListClinics
}

// A model only picks a tool and its arguments. It never writes the reply and never touches data.
public sealed record AssistantChoice(AssistantTool Tool, string? Specialty = null, string? Name = null,
    string? Area = null, decimal? MaxFee = null, string? Sort = null);

public interface IAssistantModel
{
    // Returns null when the provider cannot answer.
    Task<AssistantChoice?> ChooseAsync(string question, IReadOnlyList<string> specialties, CancellationToken ct);
}
