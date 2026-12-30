using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// The visit lifecycle at the clinic and the live queue.
public sealed class VisitService(IClinovaDbContextFactory factory, LiveAnnouncer live, TimeProvider clock)
{
    public Task<BookingView> CheckInAsync(ClaimsPrincipal actor, int id, CancellationToken ct) =>
        ChangeAsync(actor, id, AppointmentAccess.Staff, "AppointmentCheckedIn", (_, appointment, session) =>
        {
            EnsureSessionIsToday(session);
            appointment.CheckIn(clock.GetUtcNow());
            return Task.CompletedTask;
        }, ct);

    public Task<BookingView> StartAsync(ClaimsPrincipal actor, int id, CancellationToken ct) =>
        ChangeAsync(actor, id, AppointmentAccess.Doctor, "ConsultationStarted", async (db, appointment, session) =>
        {
            EnsureSessionIsToday(session);
            await EnsureIsNextAsync(db, appointment, session, ct);
            appointment.StartConsultation(clock.GetUtcNow());
            await NotifyNextInQueueAsync(db, appointment, session, ct);
        }, ct);

    public Task<BookingView> CompleteAsync(ClaimsPrincipal actor, int id, CancellationToken ct) =>
        ChangeAsync(actor, id, AppointmentAccess.Doctor, "AppointmentCompleted", async (db, appointment, _) =>
        {
            var record = await db.MedicalRecords.SingleOrDefaultAsync(r => r.AppointmentId == id, ct)
                ?? throw new InvalidOperationException("A medical record is required before completion.");
            appointment.Complete(clock.GetUtcNow(), record);
        }, ct);

    public Task<BookingView> MarkNoShowAsync(ClaimsPrincipal actor, int id, CancellationToken ct) =>
        ChangeAsync(actor, id, AppointmentAccess.Staff, "AppointmentNoShow", async (db, appointment, session) =>
        {
            await EnsureHasStartedAsync(db, appointment, session, ct);
            appointment.MarkNoShow();
        }, ct);

    public async Task<IReadOnlyList<QueueEntry>> QueueAsync(ClaimsPrincipal actor, int sessionId, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var session = await db.WorkingSessions.SingleOrDefaultAsync(s => s.Id == sessionId, ct)
            ?? throw new KeyNotFoundException();
        if (!await BookingAccess.IsStaffForSessionAsync(db, actor, session, AppointmentAccess.Staff, ct))
            throw new UnauthorizedAccessException();
        if (session.BookingType != BookingType.Queue) throw new InvalidOperationException("Not a queue session.");
        var entries = await db.Appointments.AsNoTracking()
            .Where(a => a.WorkingSessionId == sessionId && a.Status == AppointmentStatus.CheckedIn)
            .OrderBy(a => a.QueueNumber).Select(a => new { a.Id, a.QueueNumber }).ToListAsync(ct);
        return entries.Select((a, index) => new QueueEntry(a.Id, a.QueueNumber!.Value, index + 1)).ToList();
    }

    // A patient sees their own place without seeing anyone else in the queue.
    public async Task<PatientQueueView> OwnQueuePlaceAsync(ClaimsPrincipal actor, int id, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var (appointment, session, patient) =
            await BookingAccess.LoadAuthorizedAsync(db, actor, id, AppointmentAccess.PatientOrStaff, ct);
        if (!patient) throw new UnauthorizedAccessException();
        if (appointment.QueueNumber is not int number) throw new InvalidOperationException("Not a queue booking.");
        var ahead = await db.Appointments.CountAsync(a => a.WorkingSessionId == session.Id &&
            a.Status == AppointmentStatus.CheckedIn && a.QueueNumber < number, ct);
        return new(appointment.Id, number, appointment.Status, ahead);
    }

    private async Task NotifyNextInQueueAsync(IClinovaDbContext db, Appointment current, WorkingSession session,
        CancellationToken ct)
    {
        if (session.BookingType != BookingType.Queue) return;
        var next = await db.Appointments.Where(a => a.WorkingSessionId == session.Id && a.Id != current.Id &&
            a.Status == AppointmentStatus.CheckedIn).OrderBy(a => a.QueueNumber).FirstOrDefaultAsync(ct);
        if (next is null) return;
        var userId = await db.Patients.Where(p => p.Id == next.PatientId).Select(p => p.UserId).SingleAsync(ct);
        Notices.Add(db, userId, next.Id, NotificationType.QueueUpdated, clock.GetUtcNow());
    }

    // Every staff action on a visit: authorize, apply the change, audit and commit together.
    private async Task<BookingView> ChangeAsync(ClaimsPrincipal actor, int id, AppointmentAccess access,
        string auditAction,
        Func<IClinovaDbContext, Appointment, WorkingSession, Task> change, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginSchedulingAsync(ct);
        var (appointment, session, _) =
            await BookingAccess.LoadAuthorizedAsync(db, actor, id, access, ct);
        await change(db, appointment, session);
        var userId = await db.RequireUserAsync(actor, ct);
        db.Audit(userId, auditAction, nameof(Appointment), appointment.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        await live.AppointmentAsync(appointment.Id);
        return BookingAccess.View(appointment);
    }

    private void EnsureSessionIsToday(WorkingSession session)
    {
        if (!session.IsOn(ClinicTime.DateOf(clock.GetUtcNow())))
            throw new InvalidOperationException("Check-in and consultation are allowed only on the session date.");
    }

    // One consultation at a time, and queue patients are seen in order of their numbers.
    private static async Task EnsureIsNextAsync(IClinovaDbContext db, Appointment appointment,
        WorkingSession session, CancellationToken ct)
    {
        if (await db.Appointments.AnyAsync(a => a.WorkingSessionId == session.Id &&
            a.Status == AppointmentStatus.InConsultation, ct))
            throw new InvalidOperationException("A consultation is already in progress.");
        if (session.BookingType == BookingType.Queue && await db.Appointments.AnyAsync(a =>
            a.WorkingSessionId == session.Id && a.Status == AppointmentStatus.CheckedIn &&
            a.QueueNumber < appointment.QueueNumber, ct))
            throw new InvalidOperationException("An earlier checked-in patient is waiting.");
    }

    private async Task EnsureHasStartedAsync(IClinovaDbContext db, Appointment appointment,
        WorkingSession session, CancellationToken ct)
    {
        var start = session.BookingType == BookingType.Queue ? session.StartTime :
            await db.AppointmentSlots.Where(s => s.Id == appointment.AppointmentSlotId)
                .Select(s => s.StartTime).SingleAsync(ct);
        if (clock.GetUtcNow() < ClinicTime.ToUtc(session.Date, start))
            throw new InvalidOperationException("Appointment has not started.");
    }
}
