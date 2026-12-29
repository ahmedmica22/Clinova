using System.Data;
using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.Interfaces;
using Clinova.Domain;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Booking, cancellation, rescheduling, follow-ups and booking lists.
public sealed class BookingService(IClinovaDbContextFactory factory, TimeProvider clock)
{
    public async Task<BookingView> BookAsync(ClaimsPrincipal actor, BookingInput input, CancellationToken ct)
    {
        if (input.IdempotencyKey?.StartsWith("reschedule:", StringComparison.Ordinal) == true ||
            input.IdempotencyKey?.StartsWith("followup:", StringComparison.Ordinal) == true)
            throw new ArgumentException("Reserved idempotency key prefix.");
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.AcquireSchedulingLockAsync(ct);
        var appointment = await ReserveAsync(db, actor, input, ct);
        await SaveNewBookingAsync(db, actor, appointment, ct);
        await tx.CommitAsync(ct);
        return BookingAccess.View(appointment);
    }

    public async Task<BookingView> RescheduleAsync(ClaimsPrincipal actor, int id, BookingInput input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.IdempotencyKey) || input.IdempotencyKey.Length > 160)
            throw new ArgumentException("A short idempotency key is required.");
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.AcquireSchedulingLockAsync(ct);
        var (original, session, patient) = await BookingAccess.LoadAuthorizedAsync(db, actor, id, false, false, ct);
        var target = await db.WorkingSessions.SingleOrDefaultAsync(s => s.Id == input.WorkingSessionId, ct)
            ?? throw new KeyNotFoundException();
        if (session.BookingType != target.BookingType)
            throw new InvalidOperationException("Rescheduling requires the same booking mode.");
        var key = $"reschedule:{id}:{input.IdempotencyKey}";
        var userId = await db.RequireUserAsync(actor, ct);
        var existing = await db.Appointments.SingleOrDefaultAsync(a => a.CreatedByUserId == userId && a.IdempotencyKey == key, ct);
        if (existing is not null)
        {
            if (existing.WorkingSessionId != input.WorkingSessionId || existing.AppointmentSlotId != input.SlotId ||
                existing.PatientId != original.PatientId) throw new InvalidOperationException("Idempotency key mismatch.");
            return BookingAccess.View(existing);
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
        db.Audit(userId, "AppointmentRescheduledFrom", nameof(Appointment), original.Id, clock.GetUtcNow());
        db.Audit(userId, "AppointmentRescheduledTo", nameof(Appointment), replacement.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return BookingAccess.View(replacement);
    }

    public async Task<BookingView> CancelAsync(ClaimsPrincipal actor, int id, string? reason, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.AcquireSchedulingLockAsync(ct);
        var (appointment, session, patient) = await BookingAccess.LoadAuthorizedAsync(db, actor, id, false, false, ct);
        if (patient) await EnforcePatientCutoffAsync(db, appointment, session, ct);
        appointment.Cancel(clock.GetUtcNow(), reason);
        db.Audit(await db.RequireUserAsync(actor, ct), "AppointmentCancelled", nameof(Appointment), appointment.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return BookingAccess.View(appointment);
    }

    public async Task<BookingView> BookFollowUpAsync(ClaimsPrincipal actor, int previousId, BookingInput input, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(input.IdempotencyKey) || input.IdempotencyKey.Length > 160)
            throw new ArgumentException("A short idempotency key is required.");
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.AcquireSchedulingLockAsync(ct);
        var (previous, session, _) = await BookingAccess.LoadAuthorizedAsync(db, actor, previousId, false, false, ct);
        var target = await db.WorkingSessions.SingleOrDefaultAsync(s => s.Id == input.WorkingSessionId, ct)
            ?? throw new KeyNotFoundException();
        var doctor = await db.Doctors.SingleAsync(d => d.Id == session.DoctorId, ct);
        if (previous.Status != AppointmentStatus.Completed || previous.AppointmentType != AppointmentType.NewConsultation ||
            target.DoctorId != session.DoctorId)
            throw new InvalidOperationException("Follow-up is not eligible.");
        EnsureInFollowUpWindow(previous, doctor, target.Date);
        var key = $"followup:{previousId}:{input.IdempotencyKey}";
        var userId = await db.RequireUserAsync(actor, ct);
        var retry = await db.Appointments.SingleOrDefaultAsync(a => a.CreatedByUserId == userId && a.IdempotencyKey == key, ct);
        if (retry is not null && (retry.PreviousAppointmentId != previousId || retry.WorkingSessionId != target.Id ||
            retry.AppointmentSlotId != input.SlotId)) throw new InvalidOperationException("Idempotency key mismatch.");
        if (retry is not null) return BookingAccess.View(retry);
        if (await db.Appointments.AnyAsync(a => a.PreviousAppointmentId == previousId &&
            a.Status != AppointmentStatus.Cancelled, ct)) throw new InvalidOperationException("A follow-up already exists.");
        var booking = await ReserveAsync(db, actor, input with { PatientId = previous.PatientId, IdempotencyKey = key }, ct, previous);
        await SaveNewBookingAsync(db, actor, booking, ct);
        await tx.CommitAsync(ct);
        return BookingAccess.View(booking);
    }

    public async Task<IReadOnlyList<BookingView>> ListAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireUserAsync(actor, ct);
        var patientId = await db.Patients.Where(p => p.UserId == userId).Select(p => (int?)p.Id).SingleOrDefaultAsync(ct);
        var doctorId = await db.Doctors.Where(d => d.UserId == userId).Select(d => (int?)d.Id).SingleOrDefaultAsync(ct);
        var clinicId = await db.Receptionists.Where(r => r.UserId == userId).Select(r => (int?)r.ClinicId).SingleOrDefaultAsync(ct);
        if (patientId is not null) await db.RequireRoleAsync(actor, "Patient", ct);
        if (doctorId is not null) await db.RequireRoleAsync(actor, "Doctor", ct);
        if (clinicId is not null) await db.RequireRoleAsync(actor, "Receptionist", ct);
        if (patientId is null && doctorId is null && clinicId is null) throw new UnauthorizedAccessException();
        return await (from a in db.Appointments.AsNoTracking()
            join s in db.WorkingSessions on a.WorkingSessionId equals s.Id
            where (patientId != null && a.PatientId == patientId) ||
                  (doctorId != null && s.DoctorId == doctorId) || (clinicId != null && s.ClinicId == clinicId)
            orderby a.Id descending
            select new BookingView(a.Id, a.PatientId, a.WorkingSessionId, a.AppointmentSlotId, a.QueueNumber,
                a.Status, a.ConsultationFee)).Take(100).ToListAsync(ct);
    }

    private static async Task<int> AuthorizePatientAsync(IClinovaDbContext db, ClaimsPrincipal actor,
        int? patientId, WorkingSession session, CancellationToken ct)
    {
        var userId = await db.RequireUserAsync(actor, ct);
        var own = await db.Patients.Where(p => p.UserId == userId).Select(p => (int?)p.Id).SingleOrDefaultAsync(ct);
        if (own is not null)
        {
            await db.RequireRoleAsync(actor, "Patient", ct);
            if (patientId is not null && patientId != own) throw new UnauthorizedAccessException();
            return own.Value;
        }
        if (patientId is null) throw new ArgumentException("A patient is required for staff bookings.");
        var doctor = await db.Doctors.AnyAsync(d => d.UserId == userId && d.Id == session.DoctorId, ct);
        var receptionist = await db.Receptionists.AnyAsync(r => r.UserId == userId && r.ClinicId == session.ClinicId, ct);
        if (!doctor && !receptionist) throw new UnauthorizedAccessException();
        await db.RequireRoleAsync(actor, doctor ? "Doctor" : "Receptionist", ct);
        if (!await db.Patients.AnyAsync(p => p.Id == patientId, ct)) throw new KeyNotFoundException();
        return patientId.Value;
    }

    private async Task<Appointment> ReserveAsync(IClinovaDbContext db, ClaimsPrincipal actor,
        BookingInput input, CancellationToken ct, Appointment? followUpOf = null, decimal? agreedFee = null)
    {
        if (string.IsNullOrWhiteSpace(input.IdempotencyKey) || input.IdempotencyKey.Length > 200)
            throw new ArgumentException("An idempotency key is required.");
        var userId = await db.RequireUserAsync(actor, ct);
        var session = await db.WorkingSessions.SingleOrDefaultAsync(s => s.Id == input.WorkingSessionId, ct)
            ?? throw new KeyNotFoundException();
        var patientId = await AuthorizePatientAsync(db, actor, input.PatientId, session, ct);

        var existing = await FindRetryAsync(db, userId, patientId, input, followUpOf, ct);
        if (existing is not null) return existing;

        var doctor = await RequireBookableDoctorAsync(db, session, ct);
        var slot = session.BookingType == BookingType.FixedTimeSlot
            ? await RequireFreeSlotAsync(db, session, input.SlotId, ct) : null;
        await EnsureNoOverlapAsync(db, patientId, session.Date,
            slot?.StartTime ?? session.StartTime, slot?.EndTime ?? session.EndTime, ct);
        int? queueNumber = slot is null ? await TakeQueueNumberAsync(db, session, input.SlotId, ct) : null;

        var appointment = new Appointment(patientId, session.Id, slot?.Id, queueNumber,
            followUpOf is null ? AppointmentType.NewConsultation : AppointmentType.FollowUp,
            followUpOf?.Id, agreedFee ?? (followUpOf is null ? doctor.ConsultationFee : doctor.FollowUpFee),
            clock.GetUtcNow(), userId, input.IdempotencyKey);
        db.Appointments.Add(appointment);
        return appointment;
    }

    // A repeated request with the same key returns the booking it already created.
    private static async Task<Appointment?> FindRetryAsync(IClinovaDbContext db, string userId, int patientId,
        BookingInput input, Appointment? followUpOf, CancellationToken ct)
    {
        var existing = await db.Appointments.SingleOrDefaultAsync(a =>
            a.CreatedByUserId == userId && a.IdempotencyKey == input.IdempotencyKey, ct);
        if (existing is not null && (existing.PatientId != patientId ||
            existing.WorkingSessionId != input.WorkingSessionId ||
            existing.AppointmentSlotId != input.SlotId || existing.PreviousAppointmentId != followUpOf?.Id))
            throw new InvalidOperationException("Idempotency key was used for another booking.");
        return existing;
    }

    private static async Task<Doctor> RequireBookableDoctorAsync(IClinovaDbContext db, WorkingSession session,
        CancellationToken ct)
    {
        var doctor = await db.Doctors.SingleAsync(d => d.Id == session.DoctorId, ct);
        if (session.Status != WorkingSessionStatus.Scheduled || doctor.ClinicId != session.ClinicId ||
            doctor.VerificationStatus != DoctorVerificationStatus.Approved ||
            !await db.UserAccounts.AnyAsync(u => u.Id == doctor.UserId && u.IsActive, ct) ||
            !await db.Clinics.AnyAsync(c => c.Id == session.ClinicId && c.IsActive, ct))
            throw new InvalidOperationException("Session is unavailable.");
        return doctor;
    }

    private async Task<AppointmentSlot> RequireFreeSlotAsync(IClinovaDbContext db, WorkingSession session,
        int? slotId, CancellationToken ct)
    {
        var slot = await db.AppointmentSlots.SingleOrDefaultAsync(s => s.Id == slotId &&
            s.WorkingSessionId == session.Id && !s.IsBlocked, ct);
        if (slot is null || ClinicTime.ToUtc(session.Date, slot.StartTime) <= clock.GetUtcNow() ||
            await db.Appointments.AnyAsync(a => a.AppointmentSlotId == slot.Id &&
                !Appointment.ReleasedStatuses.Contains(a.Status), ct))
            throw new InvalidOperationException("Slot unavailable.");
        return slot;
    }

    // A fixed visit occupies its slot and a queue visit its whole session.
    private static async Task EnsureNoOverlapAsync(IClinovaDbContext db, int patientId, DateOnly date,
        TimeOnly start, TimeOnly end, CancellationToken ct)
    {
        if (await (from a in db.Appointments
            join w in db.WorkingSessions on a.WorkingSessionId equals w.Id
            join slot in db.AppointmentSlots on a.AppointmentSlotId equals (int?)slot.Id into slots
            from slot in slots.DefaultIfEmpty()
            where a.PatientId == patientId && w.Date == date &&
                !Appointment.ReleasedStatuses.Contains(a.Status) &&
                (slot == null ? w.StartTime : slot.StartTime) < end && start < (slot == null ? w.EndTime : slot.EndTime)
            select a.Id).AnyAsync(ct))
            throw new InvalidOperationException("Patient has an overlapping appointment.");
    }

    // No-shows keep their place; only cancellations free capacity.
    private async Task<int> TakeQueueNumberAsync(IClinovaDbContext db, WorkingSession session,
        int? slotId, CancellationToken ct)
    {
        if (slotId is not null || ClinicTime.ToUtc(session.Date, session.StartTime) <= clock.GetUtcNow())
            throw new InvalidOperationException("Queue unavailable.");
        if (await db.Appointments.CountAsync(a => a.WorkingSessionId == session.Id &&
            a.Status != AppointmentStatus.Cancelled, ct) >= session.MaxCapacity)
            throw new InvalidOperationException("Queue is full.");
        return session.NextQueueNumber();
    }

    // An idempotent retry returns a stored booking (non-zero Id) and is not audited again.
    private async Task SaveNewBookingAsync(IClinovaDbContext db, ClaimsPrincipal actor,
        Appointment appointment, CancellationToken ct)
    {
        var isNew = appointment.Id == 0;
        await db.SaveChangesAsync(ct);
        if (!isNew) return;
        db.Audit(await db.RequireUserAsync(actor, ct), "AppointmentBooked", nameof(Appointment), appointment.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
    }

    private async Task EnforcePatientCutoffAsync(IClinovaDbContext db, Appointment appointment,
        WorkingSession session, CancellationToken ct)
    {
        if (session.BookingType != BookingType.FixedTimeSlot) return;
        var start = await db.AppointmentSlots.Where(s => s.Id == appointment.AppointmentSlotId)
            .Select(s => s.StartTime).SingleAsync(ct);
        if (ClinicTime.ToUtc(session.Date, start) - clock.GetUtcNow() < TimeSpan.FromHours(2))
            throw new InvalidOperationException("The two hour cancellation window has closed.");
    }

    // The discounted visit itself, not only the booking, must fall inside the window.
    private static void EnsureInFollowUpWindow(Appointment previous, Doctor doctor, DateOnly visitDate)
    {
        if (!previous.AllowsFollowUpOn(visitDate, doctor.FollowUpValidDays))
            throw new InvalidOperationException("The visit date is outside the follow-up window.");
    }
}
