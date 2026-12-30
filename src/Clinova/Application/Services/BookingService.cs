using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Booking, cancellation, rescheduling, follow-ups and booking lists.
public sealed class BookingService(IClinovaDbContextFactory factory, LiveAnnouncer live, TimeProvider clock)
{
    private const string ReschedulePrefix = "reschedule:";
    private const string FollowUpPrefix = "followup:";

    public async Task<BookingView> BookAsync(ClaimsPrincipal actor, BookingInput input, CancellationToken ct)
    {
        if (input.IdempotencyKey?.StartsWith(ReschedulePrefix, StringComparison.Ordinal) == true ||
            input.IdempotencyKey?.StartsWith(FollowUpPrefix, StringComparison.Ordinal) == true)
            throw new ArgumentException("Reserved idempotency key prefix.");
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginSchedulingAsync(ct);
        var appointment = await BookingReservation.ReserveAsync(db, actor, input, clock.GetUtcNow(), ct);
        await SaveNewBookingAsync(db, actor, appointment, ct);
        await tx.CommitAsync(ct);
        await live.AppointmentAsync(appointment.Id);
        return BookingAccess.View(appointment);
    }

    public async Task<BookingView> RescheduleAsync(ClaimsPrincipal actor, int id, BookingInput input,
        CancellationToken ct)
    {
        RequireShortKey(input);
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginSchedulingAsync(ct);
        var (original, session, patient) = await BookingAccess.LoadAuthorizedAsync(db, actor, id, AppointmentAccess.PatientOrStaff, ct);
        var target = await RequireSessionAsync(db, input.WorkingSessionId, ct);
        if (session.BookingType != target.BookingType)
            throw new InvalidOperationException("Rescheduling requires the same booking mode.");
        var key = $"{ReschedulePrefix}{id}:{input.IdempotencyKey}";
        var userId = await db.RequireUserAsync(actor, ct);
        var retry = await FindByKeyAsync(db, userId, key, ct);
        if (retry is not null)
        {
            if (retry.WorkingSessionId != input.WorkingSessionId || retry.AppointmentSlotId != input.SlotId ||
                retry.PatientId != original.PatientId) throw new InvalidOperationException("Idempotency key mismatch.");
            return BookingAccess.View(retry);
        }
        if (target.DoctorId != session.DoctorId)
            throw new InvalidOperationException(
                "Rescheduling stays with the same doctor. Cancel and book again instead.");
        if (patient) await EnsurePatientMayRescheduleAsync(db, original, session, ct);
        var followUpOf = await CheckedFollowUpOriginAsync(db, original, session.DoctorId, target.Date, ct);

        original.Cancel(clock.GetUtcNow(), "Rescheduled");
        await db.SaveChangesAsync(ct);
        // The fee agreed at the original booking does not change.
        var replacement = await BookingReservation.ReserveAsync(db, actor,
            input with { PatientId = original.PatientId, IdempotencyKey = key }, clock.GetUtcNow(), ct,
            followUpOf, original.ConsultationFee);
        await db.SaveChangesAsync(ct);
        await MovePaymentsAsync(db, original, replacement, ct);
        db.Audit(userId, "AppointmentRescheduledFrom", nameof(Appointment), original.Id, clock.GetUtcNow());
        db.Audit(userId, "AppointmentRescheduledTo", nameof(Appointment), replacement.Id, clock.GetUtcNow());
        await Notices.RescheduledAsync(db, replacement, clock.GetUtcNow(), ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        await live.AppointmentAsync(original.Id);
        await live.AppointmentAsync(replacement.Id);
        return BookingAccess.View(replacement);
    }

    public async Task<BookingView> CancelAsync(ClaimsPrincipal actor, int id, string? reason, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginSchedulingAsync(ct);
        var (appointment, session, patient) = await BookingAccess.LoadAuthorizedAsync(db, actor, id, AppointmentAccess.PatientOrStaff, ct);
        if (patient) await EnforcePatientCutoffAsync(db, appointment, session, ct);
        appointment.Cancel(clock.GetUtcNow(), reason);
        var userId = await db.RequireUserAsync(actor, ct);
        db.Audit(userId, "AppointmentCancelled", nameof(Appointment), appointment.Id, clock.GetUtcNow());
        await Notices.CancelledAsync(db, appointment, clock.GetUtcNow(), ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        await live.AppointmentAsync(appointment.Id);
        return BookingAccess.View(appointment);
    }

    public async Task<BookingView> BookFollowUpAsync(ClaimsPrincipal actor, int previousId, BookingInput input,
        CancellationToken ct)
    {
        RequireShortKey(input);
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginSchedulingAsync(ct);
        var (previous, session, _) = await BookingAccess.LoadAuthorizedAsync(db, actor, previousId, AppointmentAccess.PatientOrStaff, ct);
        var target = await RequireSessionAsync(db, input.WorkingSessionId, ct);
        if (previous.Status != AppointmentStatus.Completed ||
            previous.AppointmentType != AppointmentType.NewConsultation || target.DoctorId != session.DoctorId)
            throw new InvalidOperationException("Follow-up is not eligible.");
        await EnsureInFollowUpWindowAsync(db, previous, session.DoctorId, target.Date, ct);

        var key = $"{FollowUpPrefix}{previousId}:{input.IdempotencyKey}";
        var userId = await db.RequireUserAsync(actor, ct);
        var retry = await FindByKeyAsync(db, userId, key, ct);
        if (retry is not null)
        {
            if (retry.PreviousAppointmentId != previousId || retry.WorkingSessionId != target.Id ||
                retry.AppointmentSlotId != input.SlotId)
                throw new InvalidOperationException("Idempotency key mismatch.");
            return BookingAccess.View(retry);
        }
        if (await db.Appointments.AnyAsync(a => a.PreviousAppointmentId == previousId &&
            a.Status != AppointmentStatus.Cancelled, ct))
            throw new InvalidOperationException("A follow-up already exists.");

        var booking = await BookingReservation.ReserveAsync(db, actor,
            input with { PatientId = previous.PatientId, IdempotencyKey = key }, clock.GetUtcNow(), ct, previous);
        await SaveNewBookingAsync(db, actor, booking, ct);
        await tx.CommitAsync(ct);
        await live.AppointmentAsync(booking.Id);
        return BookingAccess.View(booking);
    }

    // Each actor sees the bookings of their own patient, doctor or clinic profile.
    public async Task<IReadOnlyList<BookingView>> ListAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireUserAsync(actor, ct);
        var patientId = await db.Patients.Where(p => p.UserId == userId)
            .Select(p => (int?)p.Id).SingleOrDefaultAsync(ct);
        var doctorId = await db.Doctors.Where(d => d.UserId == userId)
            .Select(d => (int?)d.Id).SingleOrDefaultAsync(ct);
        var clinicId = await db.Receptionists.Where(r => r.UserId == userId)
            .Select(r => (int?)r.ClinicId).SingleOrDefaultAsync(ct);
        if (patientId is not null) await db.RequireRoleAsync(actor, Roles.Patient, ct);
        if (doctorId is not null) await db.RequireRoleAsync(actor, Roles.Doctor, ct);
        if (clinicId is not null) await db.RequireRoleAsync(actor, Roles.Receptionist, ct);
        if (patientId is null && doctorId is null && clinicId is null) throw new UnauthorizedAccessException();
        return await (from a in db.Appointments.AsNoTracking()
            join s in db.WorkingSessions on a.WorkingSessionId equals s.Id
            where (patientId != null && a.PatientId == patientId) ||
                  (doctorId != null && s.DoctorId == doctorId) || (clinicId != null && s.ClinicId == clinicId)
            orderby a.Id descending
            select new BookingView(a.Id, a.PatientId, a.WorkingSessionId, a.AppointmentSlotId, a.QueueNumber,
                a.Status, a.ConsultationFee)).Take(100).ToListAsync(ct);
    }

    private static async Task MovePaymentsAsync(IClinovaDbContext db, Appointment original,
        Appointment replacement, CancellationToken ct)
    {
        var paid = await db.Payments.Where(p => p.AppointmentId == original.Id &&
            p.TransactionStatus == TransactionStatus.Succeeded).ToListAsync(ct);
        foreach (var payment in paid) payment.TransferTo(replacement);
    }

    // Reschedule and follow-up keys are prefixed, so the caller's part must leave room for it.
    private static void RequireShortKey(BookingInput input)
    {
        if (string.IsNullOrWhiteSpace(input.IdempotencyKey) || input.IdempotencyKey.Length > 160)
            throw new ArgumentException("A short idempotency key is required.");
    }

    private static async Task<WorkingSession> RequireSessionAsync(IClinovaDbContext db, int id, CancellationToken ct) =>
        await db.WorkingSessions.SingleOrDefaultAsync(s => s.Id == id, ct) ?? throw new KeyNotFoundException();

    private static Task<Appointment?> FindByKeyAsync(IClinovaDbContext db, string userId, string key,
        CancellationToken ct) =>
        db.Appointments.SingleOrDefaultAsync(a => a.CreatedByUserId == userId && a.IdempotencyKey == key, ct);

    // An idempotent retry returns a stored booking (non-zero Id) and is not audited again.
    private async Task SaveNewBookingAsync(IClinovaDbContext db, ClaimsPrincipal actor,
        Appointment appointment, CancellationToken ct)
    {
        var isNew = appointment.Id == 0;
        await db.SaveChangesAsync(ct);
        if (!isNew) return;
        var userId = await db.RequireUserAsync(actor, ct);
        db.Audit(userId, "AppointmentBooked", nameof(Appointment), appointment.Id, clock.GetUtcNow());
        await Notices.BookedAsync(db, appointment, clock.GetUtcNow(), ct);
        await db.SaveChangesAsync(ct);
    }

    private async Task EnsurePatientMayRescheduleAsync(IClinovaDbContext db, Appointment appointment,
        WorkingSession session, CancellationToken ct)
    {
        if (session.BookingType == BookingType.Queue && appointment.Status != AppointmentStatus.Confirmed)
            throw new InvalidOperationException("A queue booking cannot be rescheduled after check-in.");
        await EnforcePatientCutoffAsync(db, appointment, session, ct);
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

    // A rescheduled follow-up must still fall inside the original visit's window.
    private static async Task<Appointment?> CheckedFollowUpOriginAsync(IClinovaDbContext db,
        Appointment appointment, int doctorId, DateOnly newDate, CancellationToken ct)
    {
        if (appointment.PreviousAppointmentId is not int previousId) return null;
        var previous = await db.Appointments.SingleAsync(a => a.Id == previousId, ct);
        await EnsureInFollowUpWindowAsync(db, previous, doctorId, newDate, ct);
        return previous;
    }

    // The discounted visit itself, not only the booking, must fall inside the window.
    private static async Task EnsureInFollowUpWindowAsync(IClinovaDbContext db, Appointment previous,
        int doctorId, DateOnly visitDate, CancellationToken ct)
    {
        var doctor = await db.Doctors.SingleAsync(d => d.Id == doctorId, ct);
        if (!previous.AllowsFollowUpOn(visitDate, doctor.FollowUpValidDays))
            throw new InvalidOperationException("The visit date is outside the follow-up window.");
    }
}
