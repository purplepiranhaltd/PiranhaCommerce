namespace PiranhaCommerce.Ecommerce;

/// <param name="UnitPrice">What each costs at this quantity (the percentage worked out from the product's regular price).</param>
public sealed record PriceBreakDto(Guid Id, int MinQuantity, decimal? Price, decimal? Percent, Guid? GroupId, string? GroupName, decimal UnitPrice);
