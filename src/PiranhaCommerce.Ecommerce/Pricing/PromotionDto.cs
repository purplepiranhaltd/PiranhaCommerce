namespace PiranhaCommerce.Ecommerce;

public sealed record PromotionDto(
    Guid Id, string Code, string? Name, PromotionKind Kind, decimal Value, decimal? MinSubtotal, DateTimeOffset? StartsUtc,
    DateTimeOffset? EndsUtc, int? MaxRedemptions, int Redeemed, bool Active, Guid? CustomerGroupId = null, string? CustomerGroupName = null);
