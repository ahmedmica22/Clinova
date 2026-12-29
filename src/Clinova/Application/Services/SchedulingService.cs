using System.Security.Claims;
using System.Data;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Clinova.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

public sealed record ScheduleInput(DayOfWeek Day, TimeOnly Start, TimeOnly End, BookingType Type,
    int? SlotMinutes, int? Capacity);
public sealed record ExceptionInput(DateOnly Date, TimeOnly? Start, TimeOnly? End,
    ScheduleExceptionType Type, string? Reason);
public sealed record SessionInput(DateOnly Date, ScheduleInput Schedule, int? ScheduleId);
public sealed record BookingInput(int WorkingSessionId, int? SlotId, int? PatientId, string IdempotencyKey);
public sealed record BookingView(int Id, int PatientId, int WorkingSessionId, int? SlotId,
    int? QueueNumber, AppointmentStatus Status, decimal Fee);
public sealed record SlotView(int Id, TimeOnly Start, TimeOnly End, bool Available);
public sealed record SessionView(int Id, int DoctorId, int ClinicId, DateOnly Date, TimeOnly Start,
    TimeOnly End, BookingType Type, int? Capacity, IReadOnlyList<SlotView> Slots);
public sealed record QueueEntry(int AppointmentId, int QueueNumber, int Position);

public sealed class SchedulingService(IClinovaDbContextFactory factory, TimeProvider clock)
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
                            a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.NoShow))).ToList()))
            .Take(100).ToListAsync(ct);
        return sessions.Where(s => ToUtc(s.Date, s.End) > clock.GetUtcNow())
            .Select(s => s with { Slots = s.Slots.Select(slot => slot with
            {
                Available = slot.Available && ToUtc(s.Date, slot.Start) > clock.GetUtcNow()
            }).ToList() }).ToList();
    }

    public async Task<object> OwnScheduleAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var doctor = await OwnDoctorAsync(db, actor, ct);
        var templates = await db.DoctorSchedules.AsNoTracking().Where(s => s.DoctorId == doctor.Id)
            .Select(s => new { s.Id, s.DayOfWeek, s.StartTime, s.EndTime, s.BookingType, s.SlotDurationMinutes, s.MaxCapacity, s.IsActive })
            .ToListAsync(ct);
        var exceptions = await db.ScheduleExceptions.AsNoTracking().Where(s => s.DoctorId == doctor.Id)
            .Select(s => new { s.Id, s.Date, s.StartTime, s.EndTime, s.ExceptionType, s.Reason }).ToListAsync(ct);
        return new { templates, exceptions };
    }

    public async Task<IReadOnlyList<QueueEntry>> QueueAsync(ClaimsPrincipal actor, int sessionId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var session = await db.WorkingSessions.SingleOrDefaultAsync(s => s.Id == sessionId, ct)
            ?? throw new KeyNotFoundException();
        if (!await IsStaffForSessionAsync(db, actor, session, false, ct)) throw new UnauthorizedAccessException();
        if (session.BookingType != BookingType.Queue) throw new InvalidOperationException("Not a queue session.");
        var entries = await db.Appointments.AsNoTracking()
            .Where(a => a.WorkingSessionId == sessionId && a.Status == AppointmentStatus.CheckedIn)
            .OrderBy(a => a.QueueNumber).Select(a => new { a.Id, a.QueueNumber }).ToListAsync(ct);
        return entries.Select((a, index) => new QueueEntry(a.Id, a.QueueNumber!.Value, index + 1)).ToList();
    }

    private static readonly TimeZoneInfo ClinicZone = TimeZoneInfo.FindSystemTimeZoneById(
        OperatingSystem.IsWindows() ? "Egypt Standard Time" : "Africa/Cairo");

    // All scheduling writes take the same transaction lock. This also protects
    // cross-row overlap checks and queue capacity against concurrent requests.
    private static Task LockAsync(IClinovaDbContext db, CancellationToken ct) => db.AcquireSchedulingLockAsync(ct);

    private static DateOnly LocalDate(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, ClinicZone).DateTime);

    private void EnsureSessionIsToday(WorkingSession session)
    {
        if (session.Date != LocalDate(clock.GetUtcNow()))
            throw new InvalidOperationException("Check-in and consultation are allowed only on the session date.");
    }

    // The discounted visit itself, not only the booking, must fall inside the window.
    private static void EnsureInFollowUpWindow(Appointment previous, Doctor doctor, DateOnly visitDate)
    {
        if (previous.CompletedAt is null ||
            visitDate > LocalDate(previous.CompletedAt.Value).AddDays(doctor.FollowUpValidDays))
            throw new InvalidOperationException("The visit date is outside the follow-up window.");
    }

    private static DateTimeOffset ToUtc(DateOnly date, TimeOnly time)
    {
        var local = date.ToDateTime(time, DateTimeKind.Unspecified);
        if (ClinicZone.IsInvalidTime(local) || ClinicZone.IsAmbiguousTime(local))
            throw new ArgumentException("The local time is ambiguous or invalid.");
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, ClinicZone));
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
        var userId = await ClinicCatalogService.RequireRoleAsync(db, actor, "Doctor", ct);
        return await db.Doctors.SingleOrDefaultAsync(d => d.UserId == userId, ct) ?? throw new UnauthorizedAccessException();
    }

    public async Task<int> AddScheduleAsync(ClaimsPrincipal actor, ScheduleInput input, CancellationToken ct)
    {
        ValidateSchedule(input);
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockAsync(db, ct);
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
        await LockAsync(db, ct);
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
        await LockAsync(db, ct);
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
        if (input.Date.DayOfWeek != input.Schedule.Day || ToUtc(input.Date, input.Schedule.Start) <= clock.GetUtcNow())
            throw new ArgumentException("Session must start in the future on the selected day.");
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockAsync(db, ct);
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
        db.Audit(doctor.UserId, "SessionCreated", nameof(WorkingSession), session.Id);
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

    private static BookingView View(Appointment a) => new(a.Id, a.PatientId, a.WorkingSessionId,
        a.AppointmentSlotId, a.QueueNumber, a.Status, a.ConsultationFee);

    private static async Task<bool> IsStaffForSessionAsync(IClinovaDbContext db, ClaimsPrincipal actor,
        WorkingSession session, bool doctorOnly, CancellationToken ct)
    {
        var userId = await ActorIdAsync(db, actor, ct);
        if (await db.Doctors.AnyAsync(d => d.UserId == userId && d.Id == session.DoctorId, ct))
        {
            await ClinicCatalogService.RequireRoleAsync(db, actor, "Doctor", ct);
            return true;
        }
        if (!doctorOnly && await db.Receptionists.AnyAsync(r => r.UserId == userId && r.ClinicId == session.ClinicId, ct))
        {
            await ClinicCatalogService.RequireRoleAsync(db, actor, "Receptionist", ct);
            return true;
        }
        return false;
    }

    private static async Task<(Appointment Appointment, WorkingSession Session, bool Patient)> LoadAuthorizedAsync(
        IClinovaDbContext db, ClaimsPrincipal actor, int id, bool staffOnly, bool doctorOnly, CancellationToken ct)
    {
        var appointment = await db.Appointments.SingleOrDefaultAsync(a => a.Id == id, ct) ?? throw new KeyNotFoundException();
        var session = await db.WorkingSessions.SingleAsync(s => s.Id == appointment.WorkingSessionId, ct);
        var userId = await ActorIdAsync(db, actor, ct);
        var patient = !staffOnly && await db.Patients.AnyAsync(p => p.Id == appointment.PatientId && p.UserId == userId, ct);
        if (patient) await ClinicCatalogService.RequireRoleAsync(db, actor, "Patient", ct);
        if (!patient && !await IsStaffForSessionAsync(db, actor, session, doctorOnly, ct))
            throw new UnauthorizedAccessException();
        return (appointment, session, patient);
    }

    private async Task EnforcePatientCutoffAsync(IClinovaDbContext db, Appointment appointment,
        WorkingSession session, CancellationToken ct)
    {
        if (session.BookingType != BookingType.FixedTimeSlot) return;
        var start = await db.AppointmentSlots.Where(s => s.Id == appointment.AppointmentSlotId)
            .Select(s => s.StartTime).SingleAsync(ct);
        if (ToUtc(session.Date, start) - clock.GetUtcNow() < TimeSpan.FromHours(2))
            throw new InvalidOperationException("The two hour cancellation window has closed.");
    }

    public async Task<BookingView> CancelAsync(ClaimsPrincipal actor, int id, string? reason, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockAsync(db, ct);
        var (appointment, session, patient) = await LoadAuthorizedAsync(db, actor, id, false, false, ct);
        if (patient) await EnforcePatientCutoffAsync(db, appointment, session, ct);
        appointment.Cancel(clock.GetUtcNow(), reason);
        db.Audit(await ActorIdAsync(db, actor, ct), "AppointmentCancelled", nameof(Appointment), appointment.Id);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return View(appointment);
    }

    public async Task<BookingView> RescheduleAsync(ClaimsPrincipal actor, int id, BookingInput input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.IdempotencyKey) || input.IdempotencyKey.Length > 160)
            throw new ArgumentException("A short idempotency key is required.");
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockAsync(db, ct);
        var (original, session, patient) = await LoadAuthorizedAsync(db, actor, id, false, false, ct);
        var target = await db.WorkingSessions.SingleOrDefaultAsync(s => s.Id == input.WorkingSessionId, ct)
            ?? throw new KeyNotFoundException();
        if (session.BookingType != target.BookingType)
            throw new InvalidOperationException("Rescheduling requires the same booking mode.");
        var key = $"reschedule:{id}:{input.IdempotencyKey}";
        var userId = await ActorIdAsync(db, actor, ct);
        var existing = await db.Appointments.SingleOrDefaultAsync(a => a.CreatedByUserId == userId && a.IdempotencyKey == key, ct);
        if (existing is not null)
        {
            if (existing.WorkingSessionId != input.WorkingSessionId || existing.AppointmentSlotId != input.SlotId ||
                existing.PatientId != original.PatientId) throw new InvalidOperationException("Idempotency key mismatch.");
            return View(existing);
        }
        if (target.DoctorId != session.DoctorId)
            throw new InvalidOperationException("Rescheduling stays with the same doctor. Cancel and book again instead.");
        if (patient && session.BookingType == BookingType.Queue && original.Status != AppointmentStatus.Confirmed)
            throw new InvalidOperationException("A queue booking cannot be rescheduled after check-in.");
        if (patient) await EnforcePatientCutoffAsync(db, original, session, ct);
        var followUpOf = original.PreviousAppointmentId is int previousId
            ? await db.Appointments.SingleAsync(a => a.Id == previousId, ct) : null;
        if (followUpOf is not null)
        {
            var doctor = await db.Doctors.SingleAsync(d => d.Id == session.DoctorId, ct);
            EnsureInFollowUpWindow(followUpOf, doctor, target.Date);
        }
        original.Cancel(clock.GetUtcNow(), "Rescheduled");
        await db.SaveChangesAsync(ct);
        // The fee agreed at the original booking does not change.
        var replacement = await ReserveAsync(db, actor,
            input with { PatientId = original.PatientId, IdempotencyKey = key }, ct, followUpOf,
            original.ConsultationFee);
        await db.SaveChangesAsync(ct);
        db.Audit(userId, "AppointmentRescheduledFrom", nameof(Appointment), original.Id);
        db.Audit(userId, "AppointmentRescheduledTo", nameof(Appointment), replacement.Id);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return View(replacement);
    }

    public async Task<BookingView> CheckInAsync(ClaimsPrincipal actor, int id, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockAsync(db, ct);
        var (appointment, session, _) = await LoadAuthorizedAsync(db, actor, id, true, false, ct);
        EnsureSessionIsToday(session);
        appointment.CheckIn(clock.GetUtcNow());
        db.Audit(await ActorIdAsync(db, actor, ct), "AppointmentCheckedIn", nameof(Appointment), appointment.Id);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return View(appointment);
    }

    public async Task<BookingView> StartAsync(ClaimsPrincipal actor, int id, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockAsync(db, ct);
        var (appointment, session, _) = await LoadAuthorizedAsync(db, actor, id, true, true, ct);
        EnsureSessionIsToday(session);
        if (await db.Appointments.AnyAsync(a => a.WorkingSessionId == session.Id &&
            a.Status == AppointmentStatus.InConsultation, ct))
            throw new InvalidOperationException("A consultation is already in progress.");
        if (session.BookingType == BookingType.Queue && await db.Appointments.AnyAsync(a =>
            a.WorkingSessionId == session.Id && a.Status == AppointmentStatus.CheckedIn &&
            a.QueueNumber < appointment.QueueNumber, ct))
            throw new InvalidOperationException("An earlier checked-in patient is waiting.");
        appointment.StartConsultation(clock.GetUtcNow());
        db.Audit(await ActorIdAsync(db, actor, ct), "ConsultationStarted", nameof(Appointment), appointment.Id);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return View(appointment);
    }

    public async Task<BookingView> CompleteAsync(ClaimsPrincipal actor, int id, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockAsync(db, ct);
        var (appointment, _, _) = await LoadAuthorizedAsync(db, actor, id, true, true, ct);
        var record = await db.MedicalRecords.SingleOrDefaultAsync(r => r.AppointmentId == id, ct)
            ?? throw new InvalidOperationException("A medical record is required before completion.");
        appointment.Complete(clock.GetUtcNow(), record);
        db.Audit(await ActorIdAsync(db, actor, ct), "AppointmentCompleted", nameof(Appointment), appointment.Id);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return View(appointment);
    }

    public async Task CloseSessionAsync(ClaimsPrincipal actor, int id, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockAsync(db, ct);
        var session = await db.WorkingSessions.SingleOrDefaultAsync(s => s.Id == id, ct) ?? throw new KeyNotFoundException();
        if (!await IsStaffForSessionAsync(db, actor, session, true, ct)) throw new UnauthorizedAccessException();
        if (clock.GetUtcNow() < ToUtc(session.Date, session.EndTime) ||
            await db.Appointments.AnyAsync(a => a.WorkingSessionId == id &&
                (a.Status == AppointmentStatus.Confirmed || a.Status == AppointmentStatus.CheckedIn ||
                 a.Status == AppointmentStatus.InConsultation), ct))
            throw new InvalidOperationException("Resolve all appointments and wait until the session ends.");
        session.Close();
        db.Audit(await ActorIdAsync(db, actor, ct), "SessionClosed", nameof(WorkingSession), session.Id);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<IReadOnlyList<BookingView>> ListAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await ActorIdAsync(db, actor, ct);
        var patientId = await db.Patients.Where(p => p.UserId == userId).Select(p => (int?)p.Id).SingleOrDefaultAsync(ct);
        var doctorId = await db.Doctors.Where(d => d.UserId == userId).Select(d => (int?)d.Id).SingleOrDefaultAsync(ct);
        var clinicId = await db.Receptionists.Where(r => r.UserId == userId).Select(r => (int?)r.ClinicId).SingleOrDefaultAsync(ct);
        if (patientId is not null) await ClinicCatalogService.RequireRoleAsync(db, actor, "Patient", ct);
        if (doctorId is not null) await ClinicCatalogService.RequireRoleAsync(db, actor, "Doctor", ct);
        if (clinicId is not null) await ClinicCatalogService.RequireRoleAsync(db, actor, "Receptionist", ct);
        if (patientId is null && doctorId is null && clinicId is null) throw new UnauthorizedAccessException();
        return await (from a in db.Appointments.AsNoTracking()
            join s in db.WorkingSessions on a.WorkingSessionId equals s.Id
            where (patientId != null && a.PatientId == patientId) ||
                  (doctorId != null && s.DoctorId == doctorId) || (clinicId != null && s.ClinicId == clinicId)
            orderby a.Id descending
            select new BookingView(a.Id, a.PatientId, a.WorkingSessionId, a.AppointmentSlotId, a.QueueNumber,
                a.Status, a.ConsultationFee)).Take(100).ToListAsync(ct);
    }

    private static async Task<string> ActorIdAsync(IClinovaDbContext db, ClaimsPrincipal actor, CancellationToken ct)
    {
        var id = actor.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? actor.FindFirst("sub")?.Value;
        if (actor.Identity?.IsAuthenticated != true || id is null ||
            !await db.UserAccounts.AnyAsync(u => u.Id == id && u.IsActive, ct)) throw new UnauthorizedAccessException();
        return id;
    }

    private static async Task<int> AuthorizePatientAsync(IClinovaDbContext db, ClaimsPrincipal actor,
        int? patientId, WorkingSession session, CancellationToken ct)
    {
        var userId = await ActorIdAsync(db, actor, ct);
        var own = await db.Patients.Where(p => p.UserId == userId).Select(p => (int?)p.Id).SingleOrDefaultAsync(ct);
        if (own is not null)
        {
            await ClinicCatalogService.RequireRoleAsync(db, actor, "Patient", ct);
            if (patientId is not null && patientId != own) throw new UnauthorizedAccessException();
            return own.Value;
        }
        if (patientId is null) throw new ArgumentException("A patient is required for staff bookings.");
        var doctor = await db.Doctors.AnyAsync(d => d.UserId == userId && d.Id == session.DoctorId, ct);
        var receptionist = await db.Receptionists.AnyAsync(r => r.UserId == userId && r.ClinicId == session.ClinicId, ct);
        if (!doctor && !receptionist) throw new UnauthorizedAccessException();
        await ClinicCatalogService.RequireRoleAsync(db, actor, doctor ? "Doctor" : "Receptionist", ct);
        if (!await db.Patients.AnyAsync(p => p.Id == patientId, ct)) throw new KeyNotFoundException();
        return patientId.Value;
    }

    public async Task<BookingView> BookAsync(ClaimsPrincipal actor, BookingInput input, CancellationToken ct)
    {
        if (input.IdempotencyKey?.StartsWith("reschedule:", StringComparison.Ordinal) == true ||
            input.IdempotencyKey?.StartsWith("followup:", StringComparison.Ordinal) == true)
            throw new ArgumentException("Reserved idempotency key prefix.");
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockAsync(db, ct);
        var appointment = await ReserveAsync(db, actor, input, ct);
        await SaveNewBookingAsync(db, actor, appointment, ct);
        await tx.CommitAsync(ct);
        return View(appointment);
    }

    private async Task<Appointment> ReserveAsync(IClinovaDbContext db, ClaimsPrincipal actor,
        BookingInput input, CancellationToken ct, Appointment? followUpOf = null, decimal? agreedFee = null)
    {
        if (string.IsNullOrWhiteSpace(input.IdempotencyKey) || input.IdempotencyKey.Length > 200)
            throw new ArgumentException("An idempotency key is required.");
        var userId = await ActorIdAsync(db, actor, ct);
        var session = await db.WorkingSessions.SingleOrDefaultAsync(s => s.Id == input.WorkingSessionId, ct)
            ?? throw new KeyNotFoundException();
        var patientId = await AuthorizePatientAsync(db, actor, input.PatientId, session, ct);
        var existing = await db.Appointments.SingleOrDefaultAsync(a =>
            a.CreatedByUserId == userId && a.IdempotencyKey == input.IdempotencyKey, ct);
        if (existing is not null)
        {
            if (existing.PatientId != patientId || existing.WorkingSessionId != session.Id ||
                existing.AppointmentSlotId != input.SlotId || existing.PreviousAppointmentId != followUpOf?.Id)
                throw new InvalidOperationException("Idempotency key was used for another booking.");
            return existing;
        }
        var doctor = await db.Doctors.SingleAsync(d => d.Id == session.DoctorId, ct);
        if (session.Status != WorkingSessionStatus.Scheduled || doctor.ClinicId != session.ClinicId ||
            doctor.VerificationStatus != DoctorVerificationStatus.Approved ||
            !await db.UserAccounts.AnyAsync(u => u.Id == doctor.UserId && u.IsActive, ct) ||
            !await db.Clinics.AnyAsync(c => c.Id == session.ClinicId && c.IsActive, ct))
            throw new InvalidOperationException("Session is unavailable.");
        int? queue = null;
        var targetSlot = input.SlotId is null ? null : await db.AppointmentSlots
            .SingleOrDefaultAsync(s => s.Id == input.SlotId && s.WorkingSessionId == session.Id, ct);
        var start = targetSlot?.StartTime ?? session.StartTime;
        var end = targetSlot?.EndTime ?? session.EndTime;
        if (await (from a in db.Appointments
            join w in db.WorkingSessions on a.WorkingSessionId equals w.Id
            join slot in db.AppointmentSlots on a.AppointmentSlotId equals (int?)slot.Id into slots
            from slot in slots.DefaultIfEmpty()
            where a.PatientId == patientId && w.Date == session.Date &&
                a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.NoShow &&
                (session.BookingType == BookingType.Queue || w.BookingType == BookingType.Queue) &&
                (slot == null ? w.StartTime : slot.StartTime) < end && start < (slot == null ? w.EndTime : slot.EndTime)
            select a.Id).AnyAsync(ct)) throw new InvalidOperationException("Patient has an overlapping appointment.");
        if (session.BookingType == BookingType.FixedTimeSlot)
        {
            var slot = await db.AppointmentSlots.SingleOrDefaultAsync(s => s.Id == input.SlotId &&
                s.WorkingSessionId == session.Id && !s.IsBlocked, ct) ?? throw new InvalidOperationException("Slot unavailable.");
            if (ToUtc(session.Date, slot.StartTime) <= clock.GetUtcNow() ||
                await db.Appointments.AnyAsync(a => a.AppointmentSlotId == slot.Id &&
                    a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.NoShow, ct))
                throw new InvalidOperationException("Slot unavailable.");
            var overlap = await (from a in db.Appointments
                join s in db.AppointmentSlots on a.AppointmentSlotId equals (int?)s.Id
                join w in db.WorkingSessions on a.WorkingSessionId equals w.Id
                where a.PatientId == patientId && w.Date == session.Date &&
                    a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.NoShow &&
                    s.StartTime < slot.EndTime && slot.StartTime < s.EndTime
                select a.Id).AnyAsync(ct);
            if (overlap) throw new InvalidOperationException("Patient has an overlapping appointment.");
        }
        else
        {
            if (input.SlotId is not null || ToUtc(session.Date, session.StartTime) <= clock.GetUtcNow())
                throw new InvalidOperationException("Queue unavailable.");
            // No-show capacity is unresolved, so count all non-cancelled bookings.
            if (await db.Appointments.CountAsync(a => a.WorkingSessionId == session.Id &&
                a.Status != AppointmentStatus.Cancelled, ct) >= session.MaxCapacity)
                throw new InvalidOperationException("Queue is full.");
            queue = session.NextQueueNumber();
        }
        var appointment = new Appointment(patientId, session.Id, input.SlotId, queue,
            followUpOf is null ? AppointmentType.NewConsultation : AppointmentType.FollowUp,
            followUpOf?.Id, agreedFee ?? (followUpOf is null ? doctor.ConsultationFee : doctor.FollowUpFee),
            clock.GetUtcNow(), userId, input.IdempotencyKey);
        db.Appointments.Add(appointment);
        return appointment;
    }

    // An idempotent retry returns a stored booking (non-zero Id) and is not audited again.
    private static async Task SaveNewBookingAsync(IClinovaDbContext db, ClaimsPrincipal actor,
        Appointment appointment, CancellationToken ct)
    {
        var isNew = appointment.Id == 0;
        await db.SaveChangesAsync(ct);
        if (!isNew) return;
        db.Audit(await ActorIdAsync(db, actor, ct), "AppointmentBooked", nameof(Appointment), appointment.Id);
        await db.SaveChangesAsync(ct);
    }

    public async Task<BookingView> BookFollowUpAsync(ClaimsPrincipal actor, int previousId, BookingInput input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.IdempotencyKey) || input.IdempotencyKey.Length > 160)
            throw new ArgumentException("A short idempotency key is required.");
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockAsync(db, ct);
        var (previous, session, _) = await LoadAuthorizedAsync(db, actor, previousId, false, false, ct);
        var target = await db.WorkingSessions.SingleOrDefaultAsync(s => s.Id == input.WorkingSessionId, ct)
            ?? throw new KeyNotFoundException();
        var doctor = await db.Doctors.SingleAsync(d => d.Id == session.DoctorId, ct);
        if (previous.Status != AppointmentStatus.Completed || previous.AppointmentType != AppointmentType.NewConsultation ||
            target.DoctorId != session.DoctorId)
            throw new InvalidOperationException("Follow-up is not eligible.");
        EnsureInFollowUpWindow(previous, doctor, target.Date);
        var key = $"followup:{previousId}:{input.IdempotencyKey}";
        var userId = await ActorIdAsync(db, actor, ct);
        var retry = await db.Appointments.SingleOrDefaultAsync(a => a.CreatedByUserId == userId && a.IdempotencyKey == key, ct);
        if (retry is not null && (retry.PreviousAppointmentId != previousId || retry.WorkingSessionId != target.Id ||
            retry.AppointmentSlotId != input.SlotId)) throw new InvalidOperationException("Idempotency key mismatch.");
        if (retry is not null) return View(retry);
        if (await db.Appointments.AnyAsync(a => a.PreviousAppointmentId == previousId &&
            a.Status != AppointmentStatus.Cancelled, ct)) throw new InvalidOperationException("A follow-up already exists.");
        var booking = await ReserveAsync(db, actor, input with { PatientId = previous.PatientId, IdempotencyKey = key }, ct, previous);
        await SaveNewBookingAsync(db, actor, booking, ct);
        await tx.CommitAsync(ct);
        return View(booking);
    }

    public async Task<BookingView> MarkNoShowAsync(ClaimsPrincipal actor, int id, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await LockAsync(db, ct);
        var (appointment, session, _) = await LoadAuthorizedAsync(db, actor, id, true, false, ct);
        var start = session.BookingType == BookingType.Queue ? session.StartTime :
            await db.AppointmentSlots.Where(s => s.Id == appointment.AppointmentSlotId).Select(s => s.StartTime).SingleAsync(ct);
        if (clock.GetUtcNow() < ToUtc(session.Date, start)) throw new InvalidOperationException("Appointment has not started.");
        appointment.MarkNoShow();
        db.Audit(await ActorIdAsync(db, actor, ct), "AppointmentNoShow", nameof(Appointment), appointment.Id);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return View(appointment);
    }
}

