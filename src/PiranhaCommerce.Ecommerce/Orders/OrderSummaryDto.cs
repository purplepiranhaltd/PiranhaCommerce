namespace PiranhaCommerce.Ecommerce;

public sealed record OrderSummaryDto(
    Guid Id, long Number, string Reference, OrderStage Stage, PaymentStatus PaymentStatus, string Email, string Currency, decimal Total, DateTimeOffset CreatedUtc,
    bool AwaitingAllocation = false);
