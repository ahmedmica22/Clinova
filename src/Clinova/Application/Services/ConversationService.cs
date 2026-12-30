using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// The patient's assistant history: list, read and delete.
public sealed class ConversationService(IClinovaDbContextFactory factory)
{
    public async Task<IReadOnlyList<ConversationView>> ListAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var patientId = await db.RequirePatientIdAsync(actor, ct);
        return await db.Conversations.AsNoTracking().Where(c => c.PatientId == patientId)
            .OrderByDescending(c => c.UpdatedAt)
            .Select(c => new ConversationView(c.Id, c.Title, c.UpdatedAt)).Take(50).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ChatMessageView>> MessagesAsync(ClaimsPrincipal actor, int id,
        CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await db.RequireOwnConversationAsync(actor, id, ct);
        var latest = await db.ChatMessages.AsNoTracking().Where(m => m.ConversationId == id)
            .OrderByDescending(m => m.Id).Take(100)
            .Select(m => new ChatMessageView(m.Id, m.SenderType, m.Content, m.CreatedAt)).ToListAsync(ct);
        latest.Reverse();
        return latest;
    }

    // The database removes the messages with their conversation.
    public async Task DeleteAsync(ClaimsPrincipal actor, int id, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        db.Conversations.Remove(await db.RequireOwnConversationAsync(actor, id, ct));
        await db.SaveChangesAsync(ct);
    }
}
