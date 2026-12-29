using System.Data;
using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.Interfaces;
using Clinova.Domain;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Weekly templates, exceptions, dated sessions and public availability.
public sealed class ScheduleService(IClinovaDbContextFactory factory, TimeProvider clock)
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
        return sessions.Where(s => ClinicTime.ToUtc(s.Date, s.End) > clock.GetUtcNow())
            .Select(s => s with { Slots = s.Slots.Select(slot => slot with
            {
                Available = slot.Available && ClinicTime.ToUtc(s.Date, slot.Start) > clock.GetUtcNow()
            }).ToList() }).ToList();
    }

    public async Task<OwnScheduleView> OwnScheduleAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var doctor = await OwnDoctorAsync(db, actor, ct);
        var templates = await db.DoctorSchedules.AsNoTracking().Where(s => s.DoctorId == doctor.Id)
            .Select(s => new ScheduleTemplateView(s.Id, s.DayOfWeek, s.StartTime, s.EndTime, s.BookingType,
                s.SlotDurationMinutes, s.MaxCapacity, s.IsActive))
            .ToListAsync(ct);
        var exceptions = await db.ScheduleExceptions.AsNoTracking().Where(s => s.DoctorId == doctor.Id)
            .Select(s => new ScheduleExceptionView(s.Id, s.Date, s.StartTime, s.EndTime, s.ExceptionType, s.Reason))
            .ToListAsync(ct);
        return new(templates, exceptions);
    }

    private static void ValidateSchedule(ScheduleInput input)
    {
        if (!Enum.IsDefined(input.Day) || input.End <= input.Start ||
            input.Type == BookingType.FixedTimeSlot && (input.SlotMinutes is null or <= 0 ||
                input.Capacity is not null || input.SlotMinutes > (input.End - input.Start).TotalMinutes) ||
            input.Type == BookingType.Queue && (input.Capacity is null or <= 0 || input.SlotMinutes is not null) ||
            !Enum.IsDefined(input.Type))
            throw new ArgumentException("Invalid schedule interval or booking mode.");
    }

    private static async Task<Doctor> OwnDoctorAsync(IClinovaDbContext db, ClaimsPrincipal actor, CancellationToken ct)
    {
        var userId = await db.RequireRoleAsync(actor, "Doctor", ct);
        return await db.Doctors.SingleOrDefaultAsync(d => d.UserId == userId, ct) ?? throw new UnauthorizedAccessException();
    }

    public async Task<int> AddScheduleAsync(ClaimsPrincipal actor, ScheduleInput input, CancellationToken ct)
    {
        ValidateSchedule(input);
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.AcquireSchedulingLockAsync(ct);
        var doctor = await OwnDoctorAsync(db, actor, ct);
        if (doctor.ClinicId is null || !await db.ClinicWorkingHours.AnyAsync(h => h.ClinicId == doctor.ClinicId &&
            h.DayOfWeek == input.Day && h.OpeningTime <= input.Start && h.ClosingTime >= input.End, ct))
            throw new InvalidOperationException("Schedule must fit clinic hours.");
        if (await db.DoctorSchedules.AnyAsync(s => s.DoctorId == doctor.Id && s.IsActive &&
            s.DayOfWeek == input.Day && s.StartTime < input.End && input.Start < s.EndTime, ct))
            throw new InvalidOperationException("Schedules overlap.");
        var schedule = new DoctorSchedule(doctor.Id, input.Day, input.Start, input.End, input.Type,
            input.SlotMinutes, input.Capacity, true);
        db.DoctorSchedules.Add(schedule);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return schedule.Id;
    }

    public async Task DeactivateScheduleAsync(ClaimsPrincipal actor, int id, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.AcquireSchedulingLockAsync(ct);
        var doctor = await OwnDoctorAsync(db, actor, ct);
        var schedule = await db.DoctorSchedules.SingleOrDefaultAsync(s => s.Id == id && s.DoctorId == doctor.Id, ct)
            ?? throw new KeyNotFoundException();
        schedule.Deactivate();
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<int> AddExceptionAsync(ClaimsPrincipal actor, ExceptionInput input, CancellationToken ct)
    {
        if (!Enum.IsDefined(input.Type) || input.Start.HasValue != input.End.HasValue ||
            input.Start is not null && input.End <= input.Start)
            throw new ArgumentException("Invalid exception interval.");
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.AcquireSchedulingLockAsync(ct);
        var doctor = await OwnDoctorAsync(db, actor, ct);
        if (await db.WorkingSessions.AnyAsync(s => s.DoctorId == doctor.Id && s.Date == input.Date &&
            s.Status != WorkingSessionStatus.Cancelled &&
            (input.Start == null || s.StartTime < input.End && input.Start < s.EndTime), ct))
            throw new InvalidOperationException("Resolve existing sessions before adding an exception.");
        var item = new ScheduleException(doctor.Id, input.Date, input.Start, input.End, input.Type, input.Reason);
        db.ScheduleExceptions.Add(item);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return item.Id;
    }

    public async Task<int> CreateSessionAsync(ClaimsPrincipal actor, SessionInput input, CancellationToken ct)
    {
        ValidateSchedule(input.Schedule);
        if (input.Date.DayOfWeek != input.Schedule.Day || ClinicTime.ToUtc(input.Date, input.Schedule.Start) <= clock.GetUtcNow())
            throw new ArgumentException("Session must start in the future on the selected day.");
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.AcquireSchedulingLockAsync(ct);
        var doctor = await OwnDoctorAsync(db, actor, ct);
        if (doctor.VerificationStatus != DoctorVerificationStatus.Approved || doctor.ClinicId is null ||
            !await db.Clinics.AnyAsync(c => c.Id == doctor.ClinicId && c.IsActive, ct))
            throw new InvalidOperationException("An approved doctor and active clinic are required.");
        if (input.ScheduleId is not null)
        {
            var template = await db.DoctorSchedules.SingleOrDefaultAsync(s => s.Id == input.ScheduleId &&
                s.DoctorId == doctor.Id && s.IsActive, ct) ?? throw new KeyNotFoundException();
            var i = input.Schedule;
            if (template.DayOfWeek != i.Day || template.StartTime != i.Start || template.EndTime != i.End ||
                template.BookingType != i.Type || template.SlotDurationMinutes != i.SlotMinutes || template.MaxCapacity != i.Capacity)
                throw new ArgumentException("Session does not match its template.");
        }
        var schedule = input.Schedule;
        if (!await db.ClinicWorkingHours.AnyAsync(h => h.ClinicId == doctor.ClinicId && h.DayOfWeek == schedule.Day &&
            h.OpeningTime <= schedule.Start && h.ClosingTime >= schedule.End, ct))
            throw new InvalidOperationException("Session must fit clinic hours.");
        if (await db.ScheduleExceptions.AnyAsync(e => e.DoctorId == doctor.Id && e.Date == input.Date &&
            (e.StartTime == null || e.StartTime < schedule.End && schedule.Start < e.EndTime), ct) ||
            await db.WorkingSessions.AnyAsync(s => s.DoctorId == doctor.Id && s.Date == input.Date &&
                s.Status != WorkingSessionStatus.Cancelled && s.StartTime < schedule.End && schedule.Start < s.EndTime, ct))
            throw new InvalidOperationException("Session overlaps an exception or another session.");
        var session = new WorkingSession(doctor.Id, doctor.ClinicId.Value, input.ScheduleId, input.Date,
            schedule.Start, schedule.End, schedule.Type, schedule.SlotMinutes, schedule.Capacity, 0, WorkingSessionStatus.Scheduled);
        db.WorkingSessions.Add(session);
        await db.SaveChangesAsync(ct);
        db.Audit(doctor.UserId, "SessionCreated", nameof(WorkingSession), session.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        if (schedule.Type == BookingType.FixedTimeSlot)
        {
            var duration = TimeSpan.FromMinutes(schedule.SlotMinutes!.Value);
            for (var start = schedule.Start; start.ToTimeSpan() + duration <= schedule.End.ToTimeSpan(); start = start.Add(duration))
                db.AppointmentSlots.Add(new AppointmentSlot(session.Id, start, start.Add(duration), false));
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
        return session.Id;
    }

    public async Task CloseSessionAsync(ClaimsPrincipal actor, int id, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.AcquireSchedulingLockAsync(ct);
        var session = await db.WorkingSessions.SingleOrDefaultAsync(s => s.Id == id, ct) ?? throw new KeyNotFoundException();
        if (!await BookingAccess.IsStaffForSessionAsync(db, actor, session, true, ct)) throw new UnauthorizedAccessException();
        if (clock.GetUtcNow() < ClinicTime.ToUtc(session.Date, session.EndTime) ||
            await db.Appointments.AnyAsync(a => a.WorkingSessionId == id &&
                (a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.CheckedIn ||
                 a.Status == AppointmentStatus.InConsultation), ct))
            throw new InvalidOperationException("Resolve all appointments and wait until the session ends.");
        session.Close();
        db.Audit(await db.RequireUserAsync(actor, ct), "SessionClosed", nameof(WorkingSession), session.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
