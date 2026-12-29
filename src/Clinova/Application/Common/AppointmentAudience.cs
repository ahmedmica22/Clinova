using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Common;

// The accounts concerned by one appointment: its patient, its doctor and the clinic's reception.
internal sealed record AppointmentAudience(string Patient, string Doctor, IReadOnlyList<string> Reception)
{
    public IReadOnlyList<string> Everyone => [Patient, Doctor, .. Reception];

    public static async Task<AppointmentAudience> ResolveAsync(IClinovaDbContext db, Appointment appointment,
        CancellationToken ct)
    {
        var session = await db.WorkingSessions.SingleAsync(s => s.Id == appointment.WorkingSessionId, ct);
        var patient = await db.Patients.Where(p => p.Id == appointment.PatientId)
            .Select(p => p.UserId).SingleAsync(ct);
        var doctor = await db.Doctors.Where(d => d.Id == session.DoctorId).Select(d => d.UserId).SingleAsync(ct);
        var reception = await db.Receptionists.Where(r => r.ClinicId == session.ClinicId)
            .Select(r => r.UserId).ToListAsync(ct);
        return new(patient, doctor, reception);
    }
}
