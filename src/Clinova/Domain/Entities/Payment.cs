using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

// One payment attempt. The amount always comes from the appointment's agreed fee.
public sealed class Payment
{
    private Payment() { }

    private Payment(Appointment appointment, PaymentMethod method, string idempotencyKey, string recordedByUserId,
        DateTimeOffset createdAt)
    {
        appointment.EnsureCanBePaid();
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(recordedByUserId);
        AppointmentId = appointment.Id;
        Amount = appointment.ConsultationFee;
        PaymentMethod = method;
        IsSimulated = method == PaymentMethod.OnlineCard;
        TransactionStatus = TransactionStatus.Pending;
        IdempotencyKey = idempotencyKey;
        RecordedByUserId = recordedByUserId;
        CreatedAt = createdAt;
    }

    public int Id { get; private set; }
    public int AppointmentId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentMethod PaymentMethod { get; private set; }
    public TransactionStatus TransactionStatus { get; private set; }
    public string? TransactionReference { get; private set; }
    public string IdempotencyKey { get; private set; } = null!;
    public bool IsSimulated { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? PaidAt { get; private set; }
    public string RecordedByUserId { get; private set; } = null!;

    // Money received at the desk. It counts as clinic revenue.
    public static Payment AtClinic(Appointment appointment, PaymentMethod method, string idempotencyKey,
        string recordedByUserId, DateTimeOffset at)
    {
        if (method is not (PaymentMethod.CashAtClinic or PaymentMethod.CardAtClinic))
            throw new ArgumentException("Choose cash or card at the clinic.");
        var payment = new Payment(appointment, method, idempotencyKey, recordedByUserId, at);
        payment.Succeed(null, at);
        return payment;
    }

    // A demonstration of online payment: never real money, never revenue.
    public static Payment SimulatedOnline(Appointment appointment, string idempotencyKey, string recordedByUserId,
        DateTimeOffset at) =>
        new(appointment, PaymentMethod.OnlineCard, idempotencyKey, recordedByUserId, at);

    public void Succeed(string? reference, DateTimeOffset at)
    {
        Finish(TransactionStatus.Succeeded, reference);
        PaidAt = at;
    }

    public void Fail(string? reference) => Finish(TransactionStatus.Failed, reference);

    // Rescheduling keeps the agreed fee, so the money follows the replacement booking.
    public void TransferTo(Appointment replacement)
    {
        if (TransactionStatus != TransactionStatus.Succeeded || replacement.Id == 0 ||
            replacement.ConsultationFee != Amount)
            throw new InvalidOperationException("Only a successful payment of the same fee can be transferred.");
        AppointmentId = replacement.Id;
    }

    // Partial payments are not offered: an appointment is paid once a successful attempt covers its fee.
    public static PaymentStatus StatusOf(decimal fee, IEnumerable<Payment> attempts) =>
        attempts.Where(p => p.TransactionStatus == TransactionStatus.Succeeded).Sum(p => p.Amount) >= fee
            ? PaymentStatus.Paid : PaymentStatus.Unpaid;

    private void Finish(TransactionStatus outcome, string? reference)
    {
        if (TransactionStatus != TransactionStatus.Pending)
            throw new InvalidOperationException("The payment attempt is already finished.");
        TransactionStatus = outcome;
        TransactionReference = reference;
    }
}
