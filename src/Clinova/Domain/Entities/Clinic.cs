using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class Clinic
{
    private Clinic() { }

    public Clinic(
        string name,
        string? description,
        string governorate,
        string area,
        string address,
        string phoneNumber,
        bool isActive,
        DateTimeOffset createdAt)
    {
        Update(name, description, governorate, area, address, phoneNumber, isActive);
        CreatedAt = createdAt;
    }

    public int Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string? Description { get; private set; }
    public string Governorate { get; private set; } = null!;
    public string Area { get; private set; } = null!;
    public string Address { get; private set; } = null!;
    public string PhoneNumber { get; private set; } = null!;
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public void Update(string name, string? description, string governorate, string area,
        string address, string phoneNumber, bool isActive)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(governorate);
        ArgumentException.ThrowIfNullOrWhiteSpace(area);
        ArgumentException.ThrowIfNullOrWhiteSpace(address);
        ArgumentException.ThrowIfNullOrWhiteSpace(phoneNumber);
        Name = name;
        Description = description;
        Governorate = governorate;
        Area = area;
        Address = address;
        PhoneNumber = phoneNumber;
        IsActive = isActive;
    }
}
