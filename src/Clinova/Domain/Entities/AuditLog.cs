using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class AuditLog
{
    private AuditLog() { }

    public AuditLog(
        string? userId,
        string action,
        string entityName,
        string entityId,
        string? description,
        DateTimeOffset createdAt)
    {
        UserId = userId;
        Action = action;
        EntityName = entityName;
        EntityId = entityId;
        Description = description;
        CreatedAt = createdAt;
    }

    public long Id { get; private set; }
    public string? UserId { get; private set; }
    public string Action { get; private set; } = null!;
    public string EntityName { get; private set; } = null!;
    public string EntityId { get; private set; } = null!;
    public string? Description { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
}
