using Clinova.Domain.Enums;

namespace Clinova.Application.DTOs;

public sealed record ClinicPaymentInput(PaymentMethod Method, string IdempotencyKey);

// CardToken is a mock token such as "mock-approved". Real card data is never accepted.
public sealed record OnlinePaymentInput(string CardToken, string IdempotencyKey);

public sealed record PaymentView(int Id, int AppointmentId, decimal Amount, PaymentMethod Method,
    TransactionStatus Status, bool IsSimulated, string? Reference, DateTimeOffset CreatedAt, DateTimeOffset? PaidAt);

public sealed record AppointmentPaymentView(int AppointmentId, decimal Fee, PaymentStatus Status,
    bool IsSimulated, IReadOnlyList<PaymentView> Attempts);

// ClinicRevenue is money received at clinics; simulated payments are reported apart.
public sealed record RevenueView(DateOnly From, DateOnly To, decimal ClinicRevenue, int ClinicPayments,
    decimal SimulatedTotal, int SimulatedPayments);
