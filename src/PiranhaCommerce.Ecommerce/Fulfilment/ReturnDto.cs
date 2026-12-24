namespace PiranhaCommerce.Ecommerce;

public sealed record ReturnDto(
    Guid Id, Guid OrderId, DateTimeOffset CreatedUtc, string Reason, string? Note, string? Actor, decimal SuggestedRefund, bool ShippingIncluded,
    IReadOnlyList<ReturnLineDto> Lines);
