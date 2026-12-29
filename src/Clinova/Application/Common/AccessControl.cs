using System.Security.Claims;
using Clinova.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Common;

// Single place for resolving the actor and checking it against current stored data.
public static class AccessControl
{
    public static string? UserId(this ClaimsPrincipal actor) =>
        actor.Identity?.IsAuthenticated == true
            ? actor.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? actor.FindFirst("sub")?.Value
            : null;

    public static async Task<string> RequireUserAsync(this IClinovaDbContext db, ClaimsPrincipal actor, CancellationToken ct)
    {
        var id = actor.UserId();
        if (id is null || !await db.UserAccounts.AnyAsync(u => u.Id == id && u.IsActive, ct))
            throw new UnauthorizedAccessException();
        return id;
    }

    public static async Task<string> RequireRoleAsync(this IClinovaDbContext db, ClaimsPrincipal actor,
        string role, CancellationToken ct)
    {
        var id = await db.RequireUserAsync(actor, ct);
        var normalized = role.ToUpperInvariant();
        if (!await db.UserRoleNames.AnyAsync(r => r.UserId == id && r.NormalizedName == normalized, ct))
            throw new UnauthorizedAccessException();
        return id;
    }
}
