using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class Conversation
{
    private Conversation() { }

    public Conversation(
        int patientId,
        string title,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt)
    {
        PatientId = patientId;
        Title = title;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public int Id { get; private set; }
    public int PatientId { get; private set; }
    public string Title { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public void Touch(DateTimeOffset at) => UpdatedAt = at;
}
