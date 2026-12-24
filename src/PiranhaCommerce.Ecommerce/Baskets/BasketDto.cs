namespace PiranhaCommerce.Ecommerce;

public sealed record BasketDto(
    Guid Id, BasketStatus Status, Guid? CustomerId, Guid? OrderId, string Currency, decimal Subtotal, IReadOnlyList<BasketLineDto> Lines,
    string? PromotionCode = null, string? VoucherLast4 = null);
