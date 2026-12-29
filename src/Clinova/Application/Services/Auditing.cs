using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;

namespace Clinova.Application.Services;

internal static class Auditing
{
    // Adds the entry to the current unit of work. No clinical or credential data belongs here.
    public static void Audit(this IClinovaDbContext db, string userId, string action, string entity, object entityId) =>
        db.AuditLogs.Add(new AuditLog(userId, action, entity, entityId.ToString()!, null, DateTimeOffset.UtcNow));
}
