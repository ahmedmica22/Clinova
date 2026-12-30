using System.Security.Claims;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Common;

// Conversations are visible to the patient who owns them and to nobody else.
public static class ConversationAccess
{
    public static async Task<int> RequirePatientIdAsync(this IClinovaDbContext db, ClaimsPrincipal actor,
        CancellationToken ct)
    {
        var userId = await db.RequireRoleAsync(actor, "Patient", ct);
        return await db.Patients.Where(p => p.UserId == userId).Select(p => p.Id).SingleAsync(ct);
    }

    public static async Task<Conversation> RequireOwnConversationAsync(this IClinovaDbContext db,
        ClaimsPrincipal actor, int id, CancellationToken ct)
    {
        var patientId = await db.RequirePatientIdAsync(actor, ct);
        return await db.Conversations.SingleOrDefaultAsync(c => c.Id == id && c.PatientId == patientId, ct)
            ?? throw new KeyNotFoundException();
    }
}
