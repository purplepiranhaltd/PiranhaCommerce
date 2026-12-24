namespace PiranhaCommerce.Ecommerce;

public sealed record DiscountRuleDto(
    Guid Id, string Name, string? Code, DiscountKind Kind, decimal Value, int? BuyQuantity, int? GetQuantity, bool AllProducts,
    IReadOnlyList<DiscountTargetDto> Products, IReadOnlyList<DiscountTargetDto> Categories, decimal? MinSubtotal, DateTimeOffset? StartsUtc, DateTimeOffset? EndsUtc,
    int Priority, DiscountStacking Stacking, int? MaxRedemptions, int Redeemed, int? MaxPerCustomer, Guid? CustomerGroupId, string? CustomerGroupName, bool Active);
