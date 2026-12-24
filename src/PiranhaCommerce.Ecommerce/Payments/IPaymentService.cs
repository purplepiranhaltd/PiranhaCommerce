using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

public interface IPaymentService
{
    IReadOnlyList<PaymentProviderDto> Providers();

    /// <summary>Oldest first. Null when the order does not exist.</summary>
    Task<IReadOnlyList<PaymentDto>?> ListAsync(Guid orderId, CancellationToken ct = default);

    /// <summary>
    /// Records money received. Conflict when it would take the order past its total, the order is cancelled, or the provider
    /// reference was already recorded. Null when the order does not exist.
    /// </summary>
    [RequiresPermission(Permissions.OrdersFulfilEverywhere)]
    Task<PaymentDto?> RecordPaymentAsync(Guid orderId, PaymentInput input, string? actor = null, CancellationToken ct = default);

    /// <summary>Records money returned. Conflict when it would return more than has been received. Null when the order does not exist.</summary>
    [RequiresPermission(Permissions.OrdersRefundEverywhere)]
    Task<PaymentDto?> RecordRefundAsync(Guid orderId, PaymentInput input, string? actor = null, CancellationToken ct = default);

    /// <summary>
    /// Gives money back onto the gift voucher the order was (partly) paid with: the voucher's balance goes up, its ledger gets a Returned row and the
    /// order a refund. Never more than the voucher paid and has not already been returned (cancelling counts), nor more than is refundable.
    /// Conflict when the order was not paid with a voucher or the amount is too much. Null when the order does not exist.
    /// </summary>
    [RequiresPermission(Permissions.OrdersRefundEverywhere)]
    Task<PaymentDto?> RefundToVoucherAsync(Guid orderId, RefundToVoucherInput input, string? actor = null, CancellationToken ct = default);
}
