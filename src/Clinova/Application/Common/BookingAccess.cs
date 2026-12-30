using System.Data;
using System.Security.Claims;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Common;

// Authorization and mapping shared by the booking use cases.
internal static class BookingAccess
{
    public static BookingView View(Appointment a) => new(a.Id, a.PatientId, a.WorkingSessionId,
        a.AppointmentSlotId, a.QueueNumber, a.Status, a.ConsultationFee);

    public static async Task<bool> IsStaffForSessionAsync(IClinovaDbContext db, ClaimsPrincipal actor,
        WorkingSession session, AppointmentAccess access, CancellationToken ct)
    {
        var userId = await db.RequireUserAsync(actor, ct);
        if (await db.Doctors.AnyAsync(d => d.UserId == userId && d.Id == session.DoctorId, ct))
        {
            await db.RequireRoleAsync(actor, Roles.Doctor, ct);
            return true;
        }
        if (access != AppointmentAccess.Doctor &&
            await db.Receptionists.AnyAsync(r => r.UserId == userId && r.ClinicId == session.ClinicId, ct))
        {
            await db.RequireRoleAsync(actor, Roles.Receptionist, ct);
            return true;
        }
        return false;
    }

    public static async Task<(Appointment Appointment, WorkingSession Session, bool Patient)> LoadAuthorizedAsync(
        IClinovaDbContext db, ClaimsPrincipal actor, int id, AppointmentAccess access, CancellationToken ct)
    {
        var appointment = await db.Appointments.SingleOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new KeyNotFoundException();
        var session = await db.WorkingSessions.SingleAsync(s => s.Id == appointment.WorkingSessionId, ct);
        var userId = await db.RequireUserAsync(actor, ct);
        var patient = access == AppointmentAccess.PatientOrStaff &&
            await db.Patients.AnyAsync(p => p.Id == appointment.PatientId && p.UserId == userId, ct);
        if (patient) await db.RequireRoleAsync(actor, Roles.Patient, ct);
        if (!patient && !await IsStaffForSessionAsync(db, actor, session, access, ct))
            throw new UnauthorizedAccessException();
        return (appointment, session, patient);
    }
}
