namespace Clinova.Application.Interfaces;

public sealed record GatewayResult(bool Approved, string Reference);

// The online card provider. Only a mock exists; no real money moves.
public interface IPaymentGateway
{
    Task<GatewayResult> ChargeAsync(string cardToken, decimal amount, CancellationToken cancellationToken);
}
