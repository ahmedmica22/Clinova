using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class Patient
{
    private Patient() { }

    public Patient(
        string userId,
        DateOnly dateOfBirth,
        Gender gender)
    {
        UserId = userId;
        DateOfBirth = dateOfBirth;
        Gender = gender;
    }

    public int Id { get; private set; }
    public string UserId { get; private set; } = null!;
    public DateOnly DateOfBirth { get; private set; }
    public Gender Gender { get; private set; }
}
