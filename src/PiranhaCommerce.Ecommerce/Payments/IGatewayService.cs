using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

public interface IGatewayService
{
    /// <summary>
    /// Opens a payment of whatever is still owed. Validation error for an unknown or non-gateway provider; conflict when nothing is
    /// owed or the order is cancelled. Null when the order does not exist.
    /// </summary>
    [RequiresPermission(Permissions.OrdersFulfilEverywhere)]
    Task<PaymentSessionDto?> StartAsync(Guid orderId, string provider, CancellationToken ct = default);

    /// <summary>
    /// Refunds part or all of one gateway payment through the gateway and books the refund. Null when the order does not exist.
    /// Validation error when the payment is not on this order or its provider cannot refund; conflict when the amount is more than
    /// can still be returned through that provider, or the gateway refuses.
    /// </summary>
    [RequiresPermission(Permissions.OrdersRefundEverywhere)]
    Task<RefundResultDto?> RefundAsync(Guid orderId, Guid paymentId, RefundStartInput input, string? actor = null, CancellationToken ct = default);

    /// <summary>
    /// Handles a gateway's webhook. Null when there is no such gateway (404). Throws <see cref="GatewayWebhookRejectedException"/> for a
    /// bad signature. Money the gateway confirms that cannot be matched or recorded is logged as an error and counted as unreconciled.
    /// </summary>
    Task<WebhookResultDto?> HandleWebhookAsync(string provider, GatewayWebhookRequest request, CancellationToken ct = default);
}
