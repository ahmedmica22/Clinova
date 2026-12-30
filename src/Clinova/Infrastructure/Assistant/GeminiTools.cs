using Clinova.Application.Interfaces;

namespace Clinova.Infrastructure.Assistant;

// The only functions Gemini is offered. Each one maps to a public lookup.
internal static class GeminiTools
{
    public static readonly IReadOnlyDictionary<string, AssistantTool> ByName = new Dictionary<string, AssistantTool>
    {
        ["search_doctors"] = AssistantTool.SearchDoctors,
        ["list_specialties"] = AssistantTool.ListSpecialties,
        ["list_clinics"] = AssistantTool.ListClinics,
        ["show_help"] = AssistantTool.Help
    };

    public static object[] Declarations(IReadOnlyList<string> specialties) =>
    [
        new
        {
            name = "search_doctors",
            description = "Find doctors by specialty, name, area or highest fee.",
            parameters = new
            {
                type = "object",
                properties = new
                {
                    specialty = new { type = "string", @enum = specialties },
                    name = new { type = "string" },
                    area = new { type = "string" },
                    maxFee = new { type = "number" },
                    sort = new { type = "string", @enum = new[] { "fee", "rating", "availability" } }
                }
            }
        },
        new { name = "list_specialties", description = "List the medical specialties offered." },
        new { name = "list_clinics", description = "List the clinics." },
        new { name = "show_help", description = "Anything else: explain what the assistant can do." }
    ];
}
