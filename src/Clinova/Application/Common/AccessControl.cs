using System.Security.Claims;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Common;

// Single place for resolving the actor and checking it against current stored data.
public static class AccessControl
{
    public static string? UserId(this ClaimsPrincipal actor) =>
        actor.Identity?.IsAuthenticated == true
            ? actor.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? actor.FindFirst("sub")?.Value
            : null;

    public static async Task<string> RequireUserAsync(this IClinovaDbContext db, ClaimsPrincipal actor,
        CancellationToken ct)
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
        if (!await db.HasRoleAsync(id, role, ct)) throw new UnauthorizedAccessException();
        return id;
    }

    // The signed-in doctor's own profile.
    public static async Task<Doctor> RequireDoctorProfileAsync(this IClinovaDbContext db, ClaimsPrincipal actor,
        CancellationToken ct)
    {
        var userId = await db.RequireRoleAsync(actor, Roles.Doctor, ct);
        return await db.Doctors.SingleOrDefaultAsync(d => d.UserId == userId, ct)
            ?? throw new UnauthorizedAccessException();
    }

    public static Task<bool> HasRoleAsync(this IClinovaDbContext db, string userId, string role, CancellationToken ct)
    {
        var normalized = role.ToUpperInvariant();
        return db.UserRoleNames.AnyAsync(r => r.UserId == userId && r.NormalizedName == normalized, ct);
    }
}
