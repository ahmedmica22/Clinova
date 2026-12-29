using System.Security.Claims;
using Clinova.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Common;

// Which part of the data a management user may see. Administrators are not limited.
internal sealed record StaffScope(int? DoctorId, int? ClinicId)
{
    public static async Task<StaffScope> ResolveAsync(IClinovaDbContext db, ClaimsPrincipal actor,
        CancellationToken ct)
    {
        var userId = await db.RequireUserAsync(actor, ct);
        if (await db.HasRoleAsync(userId, "Admin", ct)) return new(null, null);
        var doctorId = await db.Doctors.Where(d => d.UserId == userId)
            .Select(d => (int?)d.Id).SingleOrDefaultAsync(ct);
        if (doctorId is not null && await db.HasRoleAsync(userId, "Doctor", ct)) return new(doctorId, null);
        var clinicId = await db.Receptionists.Where(r => r.UserId == userId)
            .Select(r => (int?)r.ClinicId).SingleOrDefaultAsync(ct);
        if (clinicId is not null && await db.HasRoleAsync(userId, "Receptionist", ct)) return new(null, clinicId);
        throw new UnauthorizedAccessException();
    }
}
