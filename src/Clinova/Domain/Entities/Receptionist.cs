using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class Receptionist
{
    private Receptionist() { }

    public Receptionist(
        string userId,
        int clinicId)
    {
        UserId = userId;
        ClinicId = clinicId;
    }

    public int Id { get; private set; }
    public string UserId { get; private set; } = null!;
    public int ClinicId { get; private set; }

    public void AssignClinic(int clinicId) => ClinicId = clinicId;
}
