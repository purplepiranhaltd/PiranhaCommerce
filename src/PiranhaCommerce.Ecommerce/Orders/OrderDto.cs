namespace PiranhaCommerce.Ecommerce;

public sealed record OrderDto(
    Guid Id, long Number, string Reference, OrderStage Stage, Guid? CustomerId, string Email, string Currency, decimal Subtotal,
    string? ShippingMethodName, decimal ShippingTotal, string? TaxName, decimal TaxRate, decimal TaxTotal, decimal Total,
    PaymentStatus PaymentStatus, decimal AmountPaid, decimal AmountRefunded,
    string? Notes, OrderAddressDto? ShippingAddress, OrderAddressDto? BillingAddress, IReadOnlyList<OrderLineDto> Lines,
    IReadOnlyList<OrderStage> NextStages, DateTimeOffset CreatedUtc, DateTimeOffset? UpdatedUtc,
    decimal ShippingTax = 0m, IReadOnlyList<TaxLineDto>? Taxes = null, decimal DiscountTotal = 0m, string? PromotionCode = null,
    IReadOnlyList<ShipmentSummaryDto>? Shipments = null, IReadOnlyList<AppliedDiscountDto>? Discounts = null);
