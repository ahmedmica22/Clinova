using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class PrescriptionRevision
{
    private PrescriptionRevision() { }

    public PrescriptionRevision(
        int prescriptionId,
        int versionNumber,
        string? generalInstructions,
        string previousItemsSnapshot,
        string changedByUserId,
        DateTimeOffset changedAt)
    {
        PrescriptionId = prescriptionId;
        VersionNumber = versionNumber;
        GeneralInstructions = generalInstructions;
        PreviousItemsSnapshot = previousItemsSnapshot;
        ChangedByUserId = changedByUserId;
        ChangedAt = changedAt;
    }

    public int Id { get; private set; }
    public int PrescriptionId { get; private set; }
    public int VersionNumber { get; private set; }
    public string? GeneralInstructions { get; private set; }
    public string PreviousItemsSnapshot { get; private set; } = null!;
    public string ChangedByUserId { get; private set; } = null!;
    public DateTimeOffset ChangedAt { get; private set; }
}
