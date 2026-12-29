using System.Data;
using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.Interfaces;
using Clinova.Domain;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// The visit lifecycle at the clinic and the live queue.
public sealed class VisitService(IClinovaDbContextFactory factory, TimeProvider clock)
{
    public async Task<BookingView> CheckInAsync(ClaimsPrincipal actor, int id, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.AcquireSchedulingLockAsync(ct);
        var (appointment, session, _) = await BookingAccess.LoadAuthorizedAsync(db, actor, id, true, false, ct);
        EnsureSessionIsToday(session);
        appointment.CheckIn(clock.GetUtcNow());
        db.Audit(await db.RequireUserAsync(actor, ct), "AppointmentCheckedIn", nameof(Appointment), appointment.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return BookingAccess.View(appointment);
    }

    public async Task<BookingView> StartAsync(ClaimsPrincipal actor, int id, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.AcquireSchedulingLockAsync(ct);
        var (appointment, session, _) = await BookingAccess.LoadAuthorizedAsync(db, actor, id, true, true, ct);
        EnsureSessionIsToday(session);
        if (await db.Appointments.AnyAsync(a => a.WorkingSessionId == session.Id &&
            a.Status == AppointmentStatus.InConsultation, ct))
            throw new InvalidOperationException("A consultation is already in progress.");
        if (session.BookingType == BookingType.Queue && await db.Appointments.AnyAsync(a =>
            a.WorkingSessionId == session.Id && a.Status == AppointmentStatus.CheckedIn &&
            a.QueueNumber < appointment.QueueNumber, ct))
            throw new InvalidOperationException("An earlier checked-in patient is waiting.");
        appointment.StartConsultation(clock.GetUtcNow());
        db.Audit(await db.RequireUserAsync(actor, ct), "ConsultationStarted", nameof(Appointment), appointment.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return BookingAccess.View(appointment);
    }

    public async Task<BookingView> CompleteAsync(ClaimsPrincipal actor, int id, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.AcquireSchedulingLockAsync(ct);
        var (appointment, _, _) = await BookingAccess.LoadAuthorizedAsync(db, actor, id, true, true, ct);
        var record = await db.MedicalRecords.SingleOrDefaultAsync(r => r.AppointmentId == id, ct)
            ?? throw new InvalidOperationException("A medical record is required before completion.");
        appointment.Complete(clock.GetUtcNow(), record);
        db.Audit(await db.RequireUserAsync(actor, ct), "AppointmentCompleted", nameof(Appointment), appointment.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return BookingAccess.View(appointment);
    }

    public async Task<BookingView> MarkNoShowAsync(ClaimsPrincipal actor, int id, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await db.AcquireSchedulingLockAsync(ct);
        var (appointment, session, _) = await BookingAccess.LoadAuthorizedAsync(db, actor, id, true, false, ct);
        var start = session.BookingType == BookingType.Queue ? session.StartTime :
            await db.AppointmentSlots.Where(s => s.Id == appointment.AppointmentSlotId).Select(s => s.StartTime).SingleAsync(ct);
        if (clock.GetUtcNow() < ClinicTime.ToUtc(session.Date, start)) throw new InvalidOperationException("Appointment has not started.");
        appointment.MarkNoShow();
        db.Audit(await db.RequireUserAsync(actor, ct), "AppointmentNoShow", nameof(Appointment), appointment.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return BookingAccess.View(appointment);
    }

    public async Task<IReadOnlyList<QueueEntry>> QueueAsync(ClaimsPrincipal actor, int sessionId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var session = await db.WorkingSessions.SingleOrDefaultAsync(s => s.Id == sessionId, ct)
            ?? throw new KeyNotFoundException();
        if (!await BookingAccess.IsStaffForSessionAsync(db, actor, session, false, ct)) throw new UnauthorizedAccessException();
        if (session.BookingType != BookingType.Queue) throw new InvalidOperationException("Not a queue session.");
        var entries = await db.Appointments.AsNoTracking()
            .Where(a => a.WorkingSessionId == sessionId && a.Status == AppointmentStatus.CheckedIn)
            .OrderBy(a => a.QueueNumber).Select(a => new { a.Id, a.QueueNumber }).ToListAsync(ct);
        return entries.Select((a, index) => new QueueEntry(a.Id, a.QueueNumber!.Value, index + 1)).ToList();
    }

    private void EnsureSessionIsToday(WorkingSession session)
    {
        if (!session.IsOn(ClinicTime.DateOf(clock.GetUtcNow())))
            throw new InvalidOperationException("Check-in and consultation are allowed only on the session date.");
    }
}
