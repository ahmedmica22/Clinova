using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Appointment counts by state for the sessions in a date range, within the actor's scope.
public sealed class StatisticsService(IClinovaDbContextFactory factory)
{
    // Bookings that still count, per session day, within the actor's scope.
    public async Task<IReadOnlyList<DayCount>> DailyAsync(ClaimsPrincipal actor, DateOnly from, DateOnly to,
        CancellationToken ct)
    {
        if (to < from || to.DayNumber - from.DayNumber > 31)
            throw new ArgumentException("Choose a date range of up to one month.");
        await using var db = await factory.CreateAsync(ct);
        var scope = await StaffScope.ResolveAsync(db, actor, ct);
        var counts = await (from a in db.Appointments
            join s in db.WorkingSessions on a.WorkingSessionId equals s.Id
            where s.Date >= @from && s.Date <= to && a.Status != AppointmentStatus.Cancelled &&
                  (scope.DoctorId == null || s.DoctorId == scope.DoctorId) &&
                  (scope.ClinicId == null || s.ClinicId == scope.ClinicId)
            group a by s.Date into day
            select new DayCount(day.Key, day.Count())).ToListAsync(ct);
        var byDay = counts.ToDictionary(c => c.Date, c => c.Count);
        return Enumerable.Range(0, to.DayNumber - from.DayNumber + 1)
            .Select(offset => from.AddDays(offset))
            .Select(date => new DayCount(date, byDay.GetValueOrDefault(date))).ToList();
    }

    public async Task<StatisticsView> GetAsync(ClaimsPrincipal actor, DateOnly from, DateOnly to,
        CancellationToken ct)
    {
        if (to < from || to.DayNumber - from.DayNumber > 366)
            throw new ArgumentException("Choose a date range of up to one year.");
        await using var db = await factory.CreateAsync(ct);
        var scope = await StaffScope.ResolveAsync(db, actor, ct);
        var visits = from a in db.Appointments
            join s in db.WorkingSessions on a.WorkingSessionId equals s.Id
            where s.Date >= @from && s.Date <= to &&
                  (scope.DoctorId == null || s.DoctorId == scope.DoctorId) &&
                  (scope.ClinicId == null || s.ClinicId == scope.ClinicId)
            select new { a.Status, a.PatientId, s.DoctorId, s.ClinicId };
        var counts = await visits.GroupBy(v => v.Status)
            .Select(g => new StatusCount(g.Key, g.Count())).ToListAsync(ct);
        // Administrators see registered totals; others see who was involved in their visits.
        if (scope.DoctorId is null && scope.ClinicId is null)
            return new(counts, await db.Patients.CountAsync(ct),
                await db.Doctors.CountAsync(d => d.VerificationStatus == DoctorVerificationStatus.Approved, ct),
                await db.Clinics.CountAsync(c => c.IsActive, ct));
        return new(counts, await visits.Select(v => v.PatientId).Distinct().CountAsync(ct),
            await visits.Select(v => v.DoctorId).Distinct().CountAsync(ct),
            await visits.Select(v => v.ClinicId).Distinct().CountAsync(ct));
    }
}
