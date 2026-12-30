using Clinova.Application.Interfaces;
using Clinova.Domain;
using Clinova.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Common;

internal static class FutureBookings
{
    // Active bookings from today on block moving a doctor or changing a clinic.
    public static Task<bool> AnyAsync(IClinovaDbContext db, int? doctorId, int? clinicId, DateTimeOffset now,
        CancellationToken ct)
    {
        var today = ClinicTime.DateOf(now);
        return (from a in db.Appointments
                join s in db.WorkingSessions on a.WorkingSessionId equals s.Id
                where s.Date >= today && (doctorId == null || s.DoctorId == doctorId) &&
                      (clinicId == null || s.ClinicId == clinicId) &&
                      Appointment.ActiveStatuses.Contains(a.Status)
                select a.Id).AnyAsync(ct);
    }
}
