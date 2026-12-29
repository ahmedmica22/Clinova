using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class MedicalRecord
{
    private MedicalRecord() { }

    public MedicalRecord(
        int appointmentId,
        string symptoms,
        string diagnosis,
        string? clinicalNotes,
        string? treatmentPlan,
        string? followUpRecommendations,
        string? patientSummary,
        DateTimeOffset createdAt,
        DateTimeOffset? updatedAt)
    {
        AppointmentId = appointmentId;
        Symptoms = symptoms;
        Diagnosis = diagnosis;
        ClinicalNotes = clinicalNotes;
        TreatmentPlan = treatmentPlan;
        FollowUpRecommendations = followUpRecommendations;
        PatientSummary = patientSummary;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public int Id { get; private set; }
    public int AppointmentId { get; private set; }
    public string Symptoms { get; private set; } = null!;
    public string Diagnosis { get; private set; } = null!;
    public string? ClinicalNotes { get; private set; }
    public string? TreatmentPlan { get; private set; }
    public string? FollowUpRecommendations { get; private set; }
    public string? PatientSummary { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public void Update(string symptoms, string diagnosis, string? clinicalNotes, string? treatmentPlan,
        string? followUpRecommendations, string? patientSummary, DateTimeOffset at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(symptoms);
        ArgumentException.ThrowIfNullOrWhiteSpace(diagnosis);
        Symptoms = symptoms;
        Diagnosis = diagnosis;
        ClinicalNotes = clinicalNotes;
        TreatmentPlan = treatmentPlan;
        FollowUpRecommendations = followUpRecommendations;
        PatientSummary = patientSummary;
        UpdatedAt = at;
    }
}
