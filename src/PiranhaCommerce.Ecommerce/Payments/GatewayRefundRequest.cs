namespace PiranhaCommerce.Ecommerce;

/// <param name="PaymentReference">The gateway's id for the payment being refunded, as recorded when the payment was booked.</param>
public sealed record GatewayRefundRequest(Guid OrderId, string PaymentReference, decimal Amount, string Currency, string IdempotencyKey);
