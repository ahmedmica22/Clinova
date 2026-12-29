using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class MedicalAccessConsent
{
    private MedicalAccessConsent() { }

    public MedicalAccessConsent(
        int patientId,
        int doctorId,
        DateTimeOffset grantedAt,
        DateTimeOffset? expiresAt,
        DateTimeOffset? revokedAt)
    {
        PatientId = patientId;
        DoctorId = doctorId;
        GrantedAt = grantedAt;
        ExpiresAt = expiresAt;
        RevokedAt = revokedAt;
    }

    public int Id { get; private set; }
    public int PatientId { get; private set; }
    public int DoctorId { get; private set; }
    public DateTimeOffset GrantedAt { get; private set; }
    public DateTimeOffset? ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
}
