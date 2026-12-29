using Clinova.Application.Interfaces;

namespace Clinova.Infrastructure.Payments;

// Predetermined outcomes for two test tokens. Anything else, including a card number, is refused.
public sealed class MockPaymentGateway : IPaymentGateway
{
    public const string ApprovedToken = "mock-approved";
    public const string DeclinedToken = "mock-declined";

    public Task<GatewayResult> ChargeAsync(string cardToken, decimal amount, CancellationToken cancellationToken)
    {
        if (cardToken is not (ApprovedToken or DeclinedToken))
            throw new ArgumentException("Use a mock card token.");
        return Task.FromResult(new GatewayResult(cardToken == ApprovedToken, $"MOCK-{Guid.NewGuid():N}"));
    }
}
