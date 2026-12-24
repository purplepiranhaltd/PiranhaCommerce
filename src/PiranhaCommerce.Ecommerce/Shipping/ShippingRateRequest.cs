namespace PiranhaCommerce.Ecommerce;

/// <param name="GoodsValue">What the buyer pays for the goods after discounts, before shipping and tax.</param>
/// <param name="Prepared">What this provider's <see cref="IShippingRateProvider.PrepareAsync"/> returned (it may be from a moment earlier).</param>
public sealed record ShippingRateRequest(ShippingParcel Parcel, decimal GoodsValue, object? Prepared = null);
