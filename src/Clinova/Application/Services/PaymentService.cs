using System.Security.Claims;
using Clinova.Application.Common;
using Clinova.Application.DTOs;
using Clinova.Application.Interfaces;
using Clinova.Domain.Entities;
using Clinova.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Clinova.Application.Services;

// Payments at the clinic, the simulated online payment and payment history.
public sealed class PaymentService(IClinovaDbContextFactory factory, IPaymentGateway gateway,
    LiveAnnouncer live, TimeProvider clock)
{
    public async Task<PaymentView> RecordAtClinicAsync(ClaimsPrincipal actor, int appointmentId,
        ClinicPaymentInput input, CancellationToken ct)
    {
        RequireKey(input.IdempotencyKey);
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginSchedulingAsync(ct);
        var (appointment, _, _) = await BookingAccess.LoadAuthorizedAsync(db, actor, appointmentId, AppointmentAccess.Staff, ct);
        var retry = await FindRetryAsync(db, appointmentId, input.IdempotencyKey, input.Method, ct);
        if (retry is not null) return View(retry);
        await EnsureUnpaidAsync(db, appointment, ct);
        var userId = await db.RequireUserAsync(actor, ct);
        var payment = Payment.AtClinic(appointment, input.Method, input.IdempotencyKey, userId, clock.GetUtcNow());
        await SaveAsync(db, payment, userId, "PaymentRecorded", ct);
        await tx.CommitAsync(ct);
        await live.AppointmentAsync(appointmentId, LiveTopic.Payment);
        return View(payment);
    }

    public async Task<PaymentView> PayOnlineAsync(ClaimsPrincipal actor, int appointmentId,
        OnlinePaymentInput input, CancellationToken ct)
    {
        RequireKey(input.IdempotencyKey);
        await using var db = await factory.CreateAsync(ct);
        await using var tx = await db.BeginSchedulingAsync(ct);
        var (appointment, _, patient) =
            await BookingAccess.LoadAuthorizedAsync(db, actor, appointmentId, AppointmentAccess.PatientOrStaff, ct);
        if (!patient) throw new UnauthorizedAccessException();
        var retry = await FindRetryAsync(db, appointmentId, input.IdempotencyKey, PaymentMethod.OnlineCard, ct);
        if (retry is not null) return View(retry);
        await EnsureUnpaidAsync(db, appointment, ct);
        var userId = await db.RequireUserAsync(actor, ct);
        var payment = Payment.SimulatedOnline(appointment, input.IdempotencyKey, userId, clock.GetUtcNow());
        var result = await gateway.ChargeAsync(input.CardToken, payment.Amount, ct);
        if (result.Approved) payment.Succeed(result.Reference, clock.GetUtcNow());
        else payment.Fail(result.Reference);
        await SaveAsync(db, payment, userId, "SimulatedPaymentAttempted", ct);
        await tx.CommitAsync(ct);
        await live.AppointmentAsync(appointmentId, LiveTopic.Payment);
        return View(payment);
    }

    // For the patient who owns the appointment and the staff who serve it.
    public async Task<AppointmentPaymentView> ForAppointmentAsync(ClaimsPrincipal actor, int appointmentId,
        CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var (appointment, _, _) =
            await BookingAccess.LoadAuthorizedAsync(db, actor, appointmentId, AppointmentAccess.PatientOrStaff, ct);
        var attempts = await db.Payments.AsNoTracking().Where(p => p.AppointmentId == appointmentId)
            .OrderBy(p => p.Id).ToListAsync(ct);
        return new(appointmentId, appointment.ConsultationFee,
            Payment.StatusOf(appointment.ConsultationFee, attempts),
            attempts.Any(p => p.IsSimulated && p.TransactionStatus == TransactionStatus.Succeeded),
            attempts.Select(View).ToList());
    }

    public async Task<IReadOnlyList<PaymentView>> OwnHistoryAsync(ClaimsPrincipal actor, CancellationToken ct)
    {
        await using var db = await factory.CreateAsync(ct);
        var userId = await db.RequireRoleAsync(actor, Roles.Patient, ct);
        var payments = await (from payment in db.Payments.AsNoTracking()
            join a in db.Appointments on payment.AppointmentId equals a.Id
            join p in db.Patients on a.PatientId equals p.Id
            where p.UserId == userId
            orderby payment.Id descending
            select payment).Take(100).ToListAsync(ct);
        return payments.Select(View).ToList();
    }

    private static PaymentView View(Payment p) => new(p.Id, p.AppointmentId, p.Amount, p.PaymentMethod,
        p.TransactionStatus, p.IsSimulated, p.TransactionReference, p.CreatedAt, p.PaidAt);

    private static void RequireKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length > 200)
            throw new ArgumentException("An idempotency key is required.");
    }

    // A repeated request returns the attempt it already made, successful or not.
    private static async Task<Payment?> FindRetryAsync(IClinovaDbContext db, int appointmentId, string key,
        PaymentMethod method, CancellationToken ct)
    {
        var existing = await db.Payments.SingleOrDefaultAsync(p =>
            p.AppointmentId == appointmentId && p.IdempotencyKey == key, ct);
        if (existing is not null && existing.PaymentMethod != method)
            throw new InvalidOperationException("Idempotency key was used for another payment.");
        return existing;
    }

    private static async Task EnsureUnpaidAsync(IClinovaDbContext db, Appointment appointment, CancellationToken ct)
    {
        var attempts = await db.Payments.Where(p => p.AppointmentId == appointment.Id).ToListAsync(ct);
        if (attempts.Count > 0 && Payment.StatusOf(appointment.ConsultationFee, attempts) == PaymentStatus.Paid)
            throw new InvalidOperationException("The appointment is already paid.");
    }

    private async Task SaveAsync(IClinovaDbContext db, Payment payment, string userId, string action,
        CancellationToken ct)
    {
        db.Payments.Add(payment);
        await db.SaveChangesAsync(ct);
        db.Audit(userId, action, nameof(Payment), payment.Id, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);
    }
}
