using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class PrescriptionItem
{
    private PrescriptionItem() { }

    public PrescriptionItem(
        int prescriptionId,
        string medicationName,
        string dosage,
        string frequency,
        string duration,
        string? instructions)
    {
        PrescriptionId = prescriptionId;
        MedicationName = medicationName;
        Dosage = dosage;
        Frequency = frequency;
        Duration = duration;
        Instructions = instructions;
    }

    public int Id { get; private set; }
    public int PrescriptionId { get; private set; }
    public string MedicationName { get; private set; } = null!;
    public string Dosage { get; private set; } = null!;
    public string Frequency { get; private set; } = null!;
    public string Duration { get; private set; } = null!;
    public string? Instructions { get; private set; }
}
