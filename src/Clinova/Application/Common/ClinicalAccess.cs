using System.Security.Claims;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Common;

// Who may read and write clinical information.
internal static class ClinicalAccess
{
    public static async Task<(string UserId, int DoctorId)> RequireApprovedDoctorAsync(IClinovaDbContext db,
        ClaimsPrincipal actor, CancellationToken ct)
    {
        var userId = await db.RequireRoleAsync(actor, Roles.Doctor, ct);
        var doctorId = await db.Doctors
            .Where(d => d.UserId == userId && d.VerificationStatus == DoctorVerificationStatus.Approved)
            .Select(d => (int?)d.Id).SingleOrDefaultAsync(ct) ?? throw new UnauthorizedAccessException();
        return (userId, doctorId);
    }

    // Clinical writes belong to the session's doctor, during or after the consultation.
    public static async Task<(string UserId, Appointment Appointment)> RequireTreatingDoctorAsync(IClinovaDbContext db,
        ClaimsPrincipal actor, int appointmentId, CancellationToken ct)
    {
        var (userId, doctorId) = await RequireApprovedDoctorAsync(db, actor, ct);
        var appointment = await RequireOwnAppointmentAsync(db, doctorId, appointmentId, ct);
        if (appointment.Status is not (AppointmentStatus.InConsultation or AppointmentStatus.Completed))
            throw new InvalidOperationException("Start the consultation before writing clinical information.");
        return (userId, appointment);
    }

    // An appointment in one of the doctor's own sessions.
    public static async Task<Appointment> RequireOwnAppointmentAsync(IClinovaDbContext db, int doctorId,
        int appointmentId, CancellationToken ct)
    {
        var appointment = await db.Appointments.SingleOrDefaultAsync(a => a.Id == appointmentId, ct)
            ?? throw new KeyNotFoundException();
        if (!await db.WorkingSessions.AnyAsync(s => s.Id == appointment.WorkingSessionId && s.DoctorId == doctorId, ct))
            throw new UnauthorizedAccessException();
        return appointment;
    }
}
