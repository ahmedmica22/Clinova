using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Dated working sessions: creating, closing and public availability.
public sealed class SessionService(IClinovaDbContextFactory factory, LiveAnnouncer live, TimeProvider clock)
{
    public async Task<IReadOnlyList<SessionView>> AvailabilityAsync(int doctorId, DateOnly date, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var sessions = await (from s in db.WorkingSessions.AsNoTracking()
            join d in db.Doctors on s.DoctorId equals d.Id
            join u in db.UserAccounts on d.UserId equals u.Id
            join c in db.Clinics on s.ClinicId equals c.Id
            join specialty in db.Specialties on d.SpecialtyId equals specialty.Id
            where s.DoctorId == doctorId && s.Date == date && s.Status == WorkingSessionStatus.Scheduled &&
                  d.VerificationStatus == DoctorVerificationStatus.Approved && d.ClinicId == c.Id &&
                  u.IsActive && c.IsActive && specialty.IsActive
            orderby s.StartTime
            select new SessionView(s.Id, s.DoctorId, s.ClinicId, s.Date, s.StartTime, s.EndTime, s.BookingType,
                s.MaxCapacity == null ? null : s.MaxCapacity - db.Appointments.Count(a =>
                    a.WorkingSessionId == s.Id && a.Status != AppointmentStatus.Cancelled),
                db.AppointmentSlots.Where(slot => slot.WorkingSessionId == s.Id)
                    .OrderBy(slot => slot.StartTime).Select(slot => new SlotView(slot.Id, slot.StartTime, slot.EndTime,
                        !slot.IsBlocked && !db.Appointments.Any(a => a.AppointmentSlotId == slot.Id &&
                            !Appointment.ReleasedStatuses.Contains(a.Status)))).ToList()))
            .Take(100).ToListAsync(ct);
        return HidePastTimes(sessions);
    }

    public async Task<int> CreateSessionAsync(ClaimsPrincipal actor, SessionInput input, CancellationToken ct)
    {
        var schedule = input.Schedule;
        ScheduleRules.Validate(schedule);
        if (input.Date.DayOfWeek != schedule.Day || ClinicTime.ToUtc(input.Date, schedule.Start) <= clock.GetUtcNow())
            throw new ArgumentException("Session must start in the future on the selected day.");
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginSchedulingAsync(ct);
        var doctor = await ScheduleRules.OwnDoctorAsync(db, actor, ct);
        var clinicId = await RequireWorkingClinicAsync(db, doctor, ct);
        if (input.ScheduleId is int templateId)
            await EnsureMatchesTemplateAsync(db, doctor.Id, templateId, schedule, ct);
        if (!await ScheduleRules.FitsClinicHoursAsync(db, clinicId, schedule, ct))
            throw new InvalidOperationException("Session must fit clinic hours.");
        await EnsureDateIsFreeAsync(db, doctor.Id, input.Date, schedule, ct);

        var session = new WorkingSession(doctor.Id, clinicId, input.ScheduleId, input.Date, schedule.Start,
            schedule.End, schedule.Type, schedule.SlotMinutes, schedule.Capacity, 0, WorkingSessionStatus.Scheduled);
        db.WorkingSessions.Add(session);
        await db.SaveChangesAsync(ct);
        db.Audit(doctor.UserId, "SessionCreated", nameof(WorkingSession), session.Id, clock.GetUtcNow());
        AddSlots(db, session.Id, schedule);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        await live.AvailabilityAsync(session.Id);
        return session.Id;
    }

    public async Task CloseSessionAsync(ClaimsPrincipal actor, int id, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginSchedulingAsync(ct);
        var session = await db.WorkingSessions.SingleOrDefaultAsync(s => s.Id == id, ct)
            ?? throw new KeyNotFoundException();
        if (!await BookingAccess.IsStaffForSessionAsync(db, actor, session, true, ct))
            throw new UnauthorizedAccessException();
        if (clock.GetUtcNow() < ClinicTime.ToUtc(session.Date, session.EndTime) ||
            await db.Appointments.AnyAsync(a => a.WorkingSessionId == id &&
                (a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.CheckedIn ||
                 a.Status == AppointmentStatus.InConsultation), ct))
            throw new InvalidOperationException("Resolve all appointments and wait until the session ends.");
        session.Close();
        var userId = await db.RequireUserAsync(actor, ct);
        db.Audit(userId, "SessionClosed", nameof(WorkingSession), session.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        await live.AvailabilityAsync(session.Id);
    }

    private IReadOnlyList<SessionView> HidePastTimes(IReadOnlyList<SessionView> sessions)
    {
        var now = clock.GetUtcNow();
        return sessions.Where(s => ClinicTime.ToUtc(s.Date, s.End) > now)
            .Select(s => s with { Slots = s.Slots.Select(slot => slot with
            {
                Available = slot.Available && ClinicTime.ToUtc(s.Date, slot.Start) > now
            }).ToList() }).ToList();
    }

    private static async Task<int> RequireWorkingClinicAsync(IClinovaDbContext db, Doctor doctor,
        CancellationToken ct)
    {
        if (doctor.VerificationStatus != DoctorVerificationStatus.Approved || doctor.ClinicId is not int clinicId ||
            !await db.Clinics.AnyAsync(c => c.Id == clinicId && c.IsActive, ct))
            throw new InvalidOperationException("An approved doctor and active clinic are required.");
        return clinicId;
    }

    private static async Task EnsureMatchesTemplateAsync(IClinovaDbContext db, int doctorId, int templateId,
        ScheduleInput input, CancellationToken ct)
    {
        var template = await db.DoctorSchedules.SingleOrDefaultAsync(s => s.Id == templateId &&
            s.DoctorId == doctorId && s.IsActive, ct) ?? throw new KeyNotFoundException();
        if (template.DayOfWeek != input.Day || template.StartTime != input.Start || template.EndTime != input.End ||
            template.BookingType != input.Type || template.SlotDurationMinutes != input.SlotMinutes ||
            template.MaxCapacity != input.Capacity)
            throw new ArgumentException("Session does not match its template.");
    }

    private static async Task EnsureDateIsFreeAsync(IClinovaDbContext db, int doctorId, DateOnly date,
        ScheduleInput input, CancellationToken ct)
    {
        if (await db.ScheduleExceptions.AnyAsync(e => e.DoctorId == doctorId && e.Date == date &&
                (e.StartTime == null || e.StartTime < input.End && input.Start < e.EndTime), ct) ||
            await db.WorkingSessions.AnyAsync(s => s.DoctorId == doctorId && s.Date == date &&
                s.Status != WorkingSessionStatus.Cancelled && s.StartTime < input.End && input.Start < s.EndTime, ct))
            throw new InvalidOperationException("Session overlaps an exception or another session.");
    }

    private static void AddSlots(IClinovaDbContext db, int sessionId, ScheduleInput schedule)
    {
        if (schedule.Type != BookingType.FixedTimeSlot) return;
        var duration = TimeSpan.FromMinutes(schedule.SlotMinutes!.Value);
        for (var start = schedule.Start; start.ToTimeSpan() + duration <= schedule.End.ToTimeSpan();
             start = start.Add(duration))
            db.AppointmentSlots.Add(new AppointmentSlot(sessionId, start, start.Add(duration), false));
    }
}
