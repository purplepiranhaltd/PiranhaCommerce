namespace PiranhaCommerce.Shipping.Manual;

/// <param name="CountryCode">Empty for a rate set by zone (see <paramref name="ZoneId"/>).</param>
public sealed record ManualShippingRateDto(
    Guid Id, string CountryCode, int MinWeightGrams, int? MaxWeightGrams, decimal Price, Guid? ZoneId = null, string? ZoneName = null,
    decimal MinGoodsValue = 0, decimal? MaxGoodsValue = null, decimal PercentOfGoods = 0, decimal PerKg = 0);
