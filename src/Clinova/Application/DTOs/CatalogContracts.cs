using Clinova.Domain.Enums;

namespace Clinova.Application.DTOs;

public sealed record ClinicDetails(string Name, string? Description, string Governorate, string Area,
    string Address, string PhoneNumber, bool IsActive);
public sealed record DoctorDetails(int SpecialtyId, string? Biography, string Qualifications,
    int YearsOfExperience, decimal ConsultationFee, decimal FollowUpFee, int FollowUpValidDays);
public sealed record DoctorSearch(string? Name, int? SpecialtyId, string? Governorate, string? Area,
    int? ClinicId, decimal? MaxFee, double? MinRating, bool AvailableOnly = false,
    string Sort = "fee", int Page = 1, int PageSize = 20);
public sealed record DoctorResult(int Id, string Name, int SpecialtyId, string Specialty,
    int ClinicId, string Clinic, string Governorate, string Area, string? Biography,
    string Qualifications, int YearsOfExperience, bool HasPhoto,
    decimal ConsultationFee, decimal FollowUpFee, int FollowUpValidDays, double? Rating,
    bool Available, DateOnly? NextAvailableDate, string Address, int ReviewCount);
public sealed record PageResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
public sealed record ClinicOption(int Id, string Name);
public sealed record UserSummary(string UserId, string Name, string? Email, string Role, bool IsActive);
public sealed record WorkingHoursInput(DayOfWeek Day, TimeOnly Opening, TimeOnly Closing);
public sealed record ReviewDocument(int Id, VerificationDocumentType Type, DateTimeOffset UploadedAt,
    string ContentType);
public sealed record DoctorReviewItem(int Id, string Name, DoctorVerificationStatus Status,
    int? ClinicId, string Qualifications, string? Reason, IReadOnlyList<ReviewDocument> Documents);
// Everything an administrator reads before deciding about one doctor.
public sealed record DoctorApplication(DoctorReviewItem Review, string? Email, string Specialty, string? Clinic,
    int YearsOfExperience, string? Biography, decimal ConsultationFee, decimal FollowUpFee, int FollowUpValidDays,
    bool HasPhoto);
public sealed record WorkingHoursView(DayOfWeek DayOfWeek, TimeOnly OpeningTime, TimeOnly ClosingTime);
public sealed record AdminClinicView(int Id, string Name, string? Description, string Governorate, string Area,
    string Address, string PhoneNumber, bool IsActive, IReadOnlyList<WorkingHoursView> Hours);
public sealed record AdminSpecialtyView(int Id, string Name, string? Description, bool IsActive);
public sealed record AdminReceptionistView(int Id, int ClinicId, string Name, string UserId);
public sealed record AdminCatalogView(IReadOnlyList<AdminClinicView> Clinics,
    IReadOnlyList<AdminSpecialtyView> Specialties, IReadOnlyList<AdminReceptionistView> Receptionists);
public sealed record OwnProfileView(DoctorVerificationStatus Status, string? Reason, int? ClinicId,
    DoctorDetails Details, IReadOnlyList<ReviewDocument> Documents);
