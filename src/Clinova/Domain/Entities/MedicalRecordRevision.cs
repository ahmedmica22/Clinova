using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class MedicalRecordRevision
{
    private MedicalRecordRevision() { }

    public MedicalRecordRevision(
        int medicalRecordId,
        int versionNumber,
        string symptoms,
        string diagnosis,
        string? clinicalNotes,
        string? treatmentPlan,
        string? followUpRecommendations,
        string? patientSummary,
        string changedByUserId,
        DateTimeOffset changedAt)
    {
        MedicalRecordId = medicalRecordId;
        VersionNumber = versionNumber;
        Symptoms = symptoms;
        Diagnosis = diagnosis;
        ClinicalNotes = clinicalNotes;
        TreatmentPlan = treatmentPlan;
        FollowUpRecommendations = followUpRecommendations;
        PatientSummary = patientSummary;
        ChangedByUserId = changedByUserId;
        ChangedAt = changedAt;
    }

    public int Id { get; private set; }
    public int MedicalRecordId { get; private set; }
    public int VersionNumber { get; private set; }
    public string Symptoms { get; private set; } = null!;
    public string Diagnosis { get; private set; } = null!;
    public string? ClinicalNotes { get; private set; }
    public string? TreatmentPlan { get; private set; }
    public string? FollowUpRecommendations { get; private set; }
    public string? PatientSummary { get; private set; }
    public string ChangedByUserId { get; private set; } = null!;
    public DateTimeOffset ChangedAt { get; private set; }
}
