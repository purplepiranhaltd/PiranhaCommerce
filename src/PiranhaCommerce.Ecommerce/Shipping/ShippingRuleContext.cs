namespace PiranhaCommerce.Ecommerce;

/// <summary>What the shop's own rules for a method look at: the destination, the parcel, the goods and who is buying.</summary>
/// <param name="GoodsValue">The goods after discounts. Null skips the value limits (a first check made before the discounts are known).</param>
/// <param name="ProductIds">What is in the basket.</param>
internal sealed record ShippingRuleContext(string CountryCode, string? PostalCode, long WeightGrams, decimal? GoodsValue, Guid? CustomerId, IReadOnlyCollection<Guid> ProductIds);
