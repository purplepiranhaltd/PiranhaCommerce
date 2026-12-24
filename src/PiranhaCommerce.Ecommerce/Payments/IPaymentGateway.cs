namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A card or wallet gateway (Stripe, Adyen, PayPal...), written as a plugin package. It does two things: starts a payment for an
/// order and says where to send the shopper, and, later, reads the gateway's webhook and says what happened. Everything else (the
/// payment ledger, over-payment checks, idempotency, order status) stays in the core, so a gateway plugin is small.
/// Register one with <see cref="PaymentGatewayExtensions.AddPaymentGateway{T}"/>.
/// </summary>
public interface IPaymentGateway : IPaymentProvider
{
    /// <summary>
    /// Opens a payment for the amount still owed. Put <see cref="GatewayStartRequest.OrderId"/> into the gateway's metadata: the
    /// webhook must carry it back, because that is how the money is matched to the order.
    /// </summary>
    Task<GatewaySession> StartAsync(GatewayStartRequest request, CancellationToken ct = default);

    /// <summary>
    /// Verifies and reads a webhook. The gateway MUST check its signature here and throw <see cref="GatewayWebhookRejectedException"/>
    /// when it is wrong: this endpoint is public, so the signature is the only thing that makes the call trustworthy. Return no events
    /// for a webhook you do not act on (the host answers 200 so the gateway stops retrying).
    /// </summary>
    Task<IReadOnlyList<GatewayEvent>> ReadWebhookAsync(GatewayWebhookRequest request, CancellationToken ct = default);
}
