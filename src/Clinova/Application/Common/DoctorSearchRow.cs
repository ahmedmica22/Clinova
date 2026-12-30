namespace Clinova.Application.Common;

// Query projection that search filters and sorting are applied to.
internal sealed class DoctorSearchRow
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public int SpecialtyId { get; init; }
    public string Specialty { get; init; } = "";
    public int ClinicId { get; init; }
    public string Clinic { get; init; } = "";
    public string Governorate { get; init; } = "";
    public string Address { get; init; } = "";
    public string Area { get; init; } = "";
    public string? Biography { get; init; }
    public string Qualifications { get; init; } = "";
    public int YearsOfExperience { get; init; }
    public bool HasPhoto { get; init; }
    public decimal ConsultationFee { get; init; }
    public decimal FollowUpFee { get; init; }
    public int FollowUpValidDays { get; init; }
    public int ReviewCount { get; init; }
    public double? Rating { get; init; }
    public bool Available { get; init; }
    public DateOnly? NextAvailableDate { get; init; }
}
