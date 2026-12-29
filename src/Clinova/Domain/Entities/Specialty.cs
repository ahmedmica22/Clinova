using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class Specialty
{
    private Specialty() { }

    public Specialty(
        string name,
        string? description,
        bool isActive)
    {
        Name = name;
        Description = description;
        IsActive = isActive;
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }

    public void Update(string name, string? description, bool isActive)
    {
        Name = name;
        Description = description;
        IsActive = isActive;
    }
}
