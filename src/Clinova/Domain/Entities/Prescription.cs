using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class Prescription
{
    private Prescription() { }

    public Prescription(
        int medicalRecordId,
        string? generalInstructions,
        DateTimeOffset createdAt)
    {
        MedicalRecordId = medicalRecordId;
        GeneralInstructions = generalInstructions;
        CreatedAt = createdAt;
    }

    public int Id { get; private set; }
    public int MedicalRecordId { get; private set; }
    public string? GeneralInstructions { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public void Update(string? generalInstructions) => GeneralInstructions = generalInstructions;
}
