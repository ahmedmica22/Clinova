using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Administrator view of users and receptionist assignment.
public sealed class StaffService(IClinovaDbContextFactory factory, TimeProvider clock)
{
    public async Task<PageResult<UserSummary>> ListUsersAsync(ClaimsPrincipal actor, string? role,
        int page, int pageSize, CancellationToken ct)
    {
        if (page is < 1 or > 100000 || pageSize is < 1 or > 100) throw new ArgumentException("Invalid paging.");
        await using var db = await factory.CreateAsync(ct);
        await db.RequireRoleAsync(actor, "Admin", ct);
        var query = from user in db.UserAccounts
                    join membership in db.UserRoleNames on user.Id equals membership.UserId
                    select new { user.Id, user.FirstName, user.LastName, user.Email, membership.NormalizedName,
                        user.IsActive };
        if (!string.IsNullOrWhiteSpace(role))
        {
            var normalized = role.ToUpperInvariant();
            query = query.Where(u => u.NormalizedName == normalized);
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(u => u.LastName).ThenBy(u => u.Id).ThenBy(u => u.NormalizedName)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new(items.Select(u => new UserSummary(u.Id, u.FirstName + " " + u.LastName, u.Email,
            u.NormalizedName, u.IsActive)).ToList(), total, page, pageSize);
    }

    public async Task AssignReceptionistAsync(ClaimsPrincipal actor, int receptionistId, int clinicId,
        CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var adminId = await db.RequireRoleAsync(actor, "Admin", ct);
        if (!await db.Clinics.AnyAsync(c => c.Id == clinicId && c.IsActive, ct)) throw new KeyNotFoundException();
        var receptionist = await db.Receptionists.SingleOrDefaultAsync(r => r.Id == receptionistId, ct)
            ?? throw new KeyNotFoundException();
        receptionist.AssignClinic(clinicId);
        db.Audit(adminId, "ReceptionistAssigned", nameof(Receptionist), receptionist.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
    }
}
