using Clinova.Domain.Enums;

namespace Clinova.Domain.Entities;

public sealed class Payment
{
    private Payment() { }

    public Payment(
        int appointmentId,
        decimal amount,
        PaymentMethod paymentMethod,
        TransactionStatus transactionStatus,
        string? transactionReference,
        string idempotencyKey,
        bool isSimulated,
        DateTimeOffset createdAt,
        DateTimeOffset? paidAt,
        string recordedByUserId)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);
        AppointmentId = appointmentId;
        Amount = amount;
        PaymentMethod = paymentMethod;
        TransactionStatus = transactionStatus;
        TransactionReference = transactionReference;
        IdempotencyKey = idempotencyKey;
        IsSimulated = isSimulated;
        CreatedAt = createdAt;
        PaidAt = paidAt;
        RecordedByUserId = recordedByUserId;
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
}
