using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class Doctor
{
    private Doctor() { }

    public Doctor(
        string userId,
        int? clinicId,
        int specialtyId,
        string? biography,
        string qualifications,
        int yearsOfExperience,
        decimal consultationFee,
        decimal followUpFee,
        int followUpValidDays,
        DoctorVerificationStatus verificationStatus,
        string? rejectionReason,
        DateTimeOffset? verifiedAt,
        string? verifiedByUserId)
    {
        UserId = userId;
        ClinicId = clinicId;
        SpecialtyId = specialtyId;
        Biography = biography;
        Qualifications = qualifications;
        YearsOfExperience = yearsOfExperience;
        ConsultationFee = consultationFee;
        FollowUpFee = followUpFee;
        FollowUpValidDays = followUpValidDays;
        VerificationStatus = verificationStatus;
        RejectionReason = rejectionReason;
        VerifiedAt = verifiedAt;
        VerifiedByUserId = verifiedByUserId;
    }

    public int Id { get; private set; }
    public string UserId { get; private set; } = null!;
    public int? ClinicId { get; private set; }
    public int SpecialtyId { get; private set; }
    public string? Biography { get; private set; }
    public string Qualifications { get; private set; } = null!;
    public int YearsOfExperience { get; private set; }
    public decimal ConsultationFee { get; private set; }
    public decimal FollowUpFee { get; private set; }
    public int FollowUpValidDays { get; private set; }
    public DoctorVerificationStatus VerificationStatus { get; private set; }
    public string? RejectionReason { get; private set; }
    public DateTimeOffset? VerifiedAt { get; private set; }
    public string? VerifiedByUserId { get; private set; }

    public void UpdateProfessionalDetails(int specialtyId, string? biography, string qualifications,
        int yearsOfExperience, decimal consultationFee, decimal followUpFee, int followUpValidDays)
    {
        if (specialtyId <= 0 || string.IsNullOrWhiteSpace(qualifications) || yearsOfExperience < 0 ||
            consultationFee < 0 || followUpFee < 0 || followUpValidDays < 0)
            throw new ArgumentException("Invalid professional details.");
        SpecialtyId = specialtyId;
        Biography = biography;
        Qualifications = qualifications;
        YearsOfExperience = yearsOfExperience;
        ConsultationFee = consultationFee;
        FollowUpFee = followUpFee;
        FollowUpValidDays = followUpValidDays;
    }

    public void SubmitForReview()
    {
        VerificationStatus = DoctorVerificationStatus.Pending;
        RejectionReason = null;
        VerifiedAt = null;
        VerifiedByUserId = null;
    }

    public void Review(bool approved, int? clinicId, string? reason, string reviewerId, DateTimeOffset at)
    {
        if (VerificationStatus != DoctorVerificationStatus.Pending)
            throw new InvalidOperationException("Only pending doctors can be reviewed.");
        if (approved && clinicId is null || !approved && string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Approval requires a clinic and rejection requires a reason.");
        if (approved) ClinicId = clinicId;
        VerificationStatus = approved ? DoctorVerificationStatus.Approved : DoctorVerificationStatus.Rejected;
        RejectionReason = approved ? null : reason;
        VerifiedAt = at;
        VerifiedByUserId = reviewerId;
    }

    public void AssignClinic(int clinicId) => ClinicId = clinicId;
}
