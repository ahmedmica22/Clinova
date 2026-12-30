using System.Security.Claims;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Common;

// Which part of the data a management user may see. Administrators are not limited.
internal sealed record StaffScope(int? DoctorId, int? ClinicId)
{
    public IQueryable<WorkingSession> Sessions(IClinovaDbContext db) =>
        db.WorkingSessions.Where(s => (DoctorId == null || s.DoctorId == DoctorId) &&
            (ClinicId == null || s.ClinicId == ClinicId));

    public static async Task<StaffScope> ResolveAsync(IClinovaDbContext db, ClaimsPrincipal actor,
        CancellationToken ct)
    {
        var userId = await db.RequireUserAsync(actor, ct);
        if (await db.HasRoleAsync(userId, Roles.Admin, ct)) return new(null, null);
        var doctorId = await db.Doctors.Where(d => d.UserId == userId)
            .Select(d => (int?)d.Id).SingleOrDefaultAsync(ct);
        if (doctorId is not null && await db.HasRoleAsync(userId, Roles.Doctor, ct)) return new(doctorId, null);
        var clinicId = await db.Receptionists.Where(r => r.UserId == userId)
            .Select(r => (int?)r.ClinicId).SingleOrDefaultAsync(ct);
        if (clinicId is not null && await db.HasRoleAsync(userId, Roles.Receptionist, ct)) return new(null, clinicId);
        throw new UnauthorizedAccessException();
    }
}
