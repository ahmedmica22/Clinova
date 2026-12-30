using System.Security.Claims;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Common;

// The rules that turn a booking request into an appointment. The caller owns the scheduling transaction.
internal static class BookingReservation
{
    public static async Task<Appointment> ReserveAsync(IClinovaDbContext db, ClaimsPrincipal actor,
        BookingInput input, DateTimeOffset now, CancellationToken ct,
        Appointment? followUpOf = null, decimal? agreedFee = null)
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
            ? await RequireFreeSlotAsync(db, session, input.SlotId, now, ct) : null;
        await EnsureNoOverlapAsync(db, patientId, session.Date,
            slot?.StartTime ?? session.StartTime, slot?.EndTime ?? session.EndTime, ct);
        int? queueNumber = slot is null ? await TakeQueueNumberAsync(db, session, input.SlotId, now, ct) : null;

        var appointment = new Appointment(patientId, session.Id, slot?.Id, queueNumber,
            followUpOf is null ? AppointmentType.NewConsultation : AppointmentType.FollowUp,
            followUpOf?.Id, agreedFee ?? (followUpOf is null ? doctor.ConsultationFee : doctor.FollowUpFee),
            now, userId, input.IdempotencyKey);
        db.Appointments.Add(appointment);
        return appointment;
    }

    // Patients book for themselves; staff book for a patient within their own doctor or clinic.
    private static async Task<int> AuthorizePatientAsync(IClinovaDbContext db, ClaimsPrincipal actor,
        int? patientId, WorkingSession session, CancellationToken ct)
    {
        var userId = await db.RequireUserAsync(actor, ct);
        var own = await db.Patients.Where(p => p.UserId == userId).Select(p => (int?)p.Id).SingleOrDefaultAsync(ct);
        if (own is not null)
        {
            await db.RequireRoleAsync(actor, Roles.Patient, ct);
            if (patientId is not null && patientId != own) throw new UnauthorizedAccessException();
            return own.Value;
        }
        if (patientId is null) throw new ArgumentException("A patient is required for staff bookings.");
        if (!await BookingAccess.IsStaffForSessionAsync(db, actor, session, AppointmentAccess.Staff, ct))
            throw new UnauthorizedAccessException();
        if (!await db.Patients.AnyAsync(p => p.Id == patientId, ct)) throw new KeyNotFoundException();
        return patientId.Value;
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

    private static async Task<AppointmentSlot> RequireFreeSlotAsync(IClinovaDbContext db, WorkingSession session,
        int? slotId, DateTimeOffset now, CancellationToken ct)
    {
        var slot = await db.AppointmentSlots.SingleOrDefaultAsync(s => s.Id == slotId &&
            s.WorkingSessionId == session.Id && !s.IsBlocked, ct);
        if (slot is null || ClinicTime.ToUtc(session.Date, slot.StartTime) <= now ||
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
    private static async Task<int> TakeQueueNumberAsync(IClinovaDbContext db, WorkingSession session,
        int? slotId, DateTimeOffset now, CancellationToken ct)
    {
        if (slotId is not null || ClinicTime.ToUtc(session.Date, session.StartTime) <= now)
            throw new InvalidOperationException("Queue unavailable.");
        if (await db.Appointments.CountAsync(a => a.WorkingSessionId == session.Id &&
            a.Status != AppointmentStatus.Cancelled, ct) >= session.MaxCapacity)
            throw new InvalidOperationException("Queue is full.");
        return session.NextQueueNumber();
    }
}
