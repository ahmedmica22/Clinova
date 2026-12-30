using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// The signed-in patient's own appointments, newest visit first.
public sealed class PatientAppointmentService(IClinovaDbContextFactory factory)
{
    public async Task<IReadOnlyList<PatientAppointmentView>> ListAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireRoleAsync(actor, "Patient", ct);
        return await (
            from a in db.Appointments.AsNoTracking()
            join p in db.Patients on a.PatientId equals p.Id
            join s in db.WorkingSessions on a.WorkingSessionId equals s.Id
            join d in db.Doctors on s.DoctorId equals d.Id
            join u in db.UserAccounts on d.UserId equals u.Id
            join c in db.Clinics on s.ClinicId equals c.Id
            where p.UserId == userId
            orderby s.Date descending, a.Id descending
            select new PatientAppointmentView(a.Id, d.Id, u.FirstName + " " + u.LastName, c.Name, s.Date,
                db.AppointmentSlots.Where(slot => slot.Id == a.AppointmentSlotId)
                    .Select(slot => (TimeOnly?)slot.StartTime).SingleOrDefault() ?? s.StartTime,
                s.BookingType, a.AppointmentType, a.QueueNumber, a.Status, a.ConsultationFee,
                db.Payments.Any(x => x.AppointmentId == a.Id && x.TransactionStatus == TransactionStatus.Succeeded),
                db.Reviews.Any(r => r.AppointmentId == a.Id)))
            .Take(100).ToListAsync(ct);
    }
}
