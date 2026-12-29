namespace Clinova.Application.DTOs;

// ExpectedVersion is null when creating and the version last read when updating.
public sealed record RecordInput(string Symptoms, string Diagnosis, string? ClinicalNotes,
    string? TreatmentPlan, string? FollowUpRecommendations, string? PatientSummary, int? ExpectedVersion);

public sealed record ItemInput(string MedicationName, string Dosage, string Frequency,
    string Duration, string? Instructions);

public sealed record PrescriptionInput(string? GeneralInstructions, IReadOnlyList<ItemInput> Items,
    int? ExpectedVersion);

public sealed record PrescriptionView(int Id, int Version, string? GeneralInstructions,
    DateTimeOffset CreatedAt, IReadOnlyList<ItemInput> Items);

public sealed record RecordView(int Id, int AppointmentId, int DoctorId, string Doctor, DateOnly VisitDate,
    int Version, string Symptoms, string Diagnosis, string? ClinicalNotes, string? TreatmentPlan,
    string? FollowUpRecommendations, string? PatientSummary, DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt, IReadOnlyList<PrescriptionView> Prescriptions);

public sealed record RecordRevisionView(int Version, string Symptoms, string Diagnosis, string? ClinicalNotes,
    string? TreatmentPlan, string? FollowUpRecommendations, string? PatientSummary, DateTimeOffset ChangedAt);

public sealed record PrescriptionRevisionView(int Version, string? GeneralInstructions,
    IReadOnlyList<ItemInput> Items, DateTimeOffset ChangedAt);
