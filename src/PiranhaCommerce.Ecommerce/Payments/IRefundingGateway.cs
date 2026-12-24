namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A gateway that can also send money back to the buyer's card. Optional: a gateway without it simply cannot refund from the admin
/// (staff record a refund they made elsewhere instead). Implement it on the same class as <see cref="IPaymentGateway"/>.
/// </summary>
public interface IRefundingGateway : IPaymentGateway
{
    /// <summary>
    /// Asks the gateway to refund part or all of one payment. The core has already checked the amount against what was paid and not
    /// yet returned. <see cref="GatewayRefundRequest.IdempotencyKey"/> must make a repeat of the same request harmless (pass it on to
    /// the gateway), so a double click or a retry cannot refund twice. Throw <see cref="GatewayException"/> when it is refused.
    /// </summary>
    Task<GatewayRefund> RefundAsync(GatewayRefundRequest request, CancellationToken ct = default);
}
