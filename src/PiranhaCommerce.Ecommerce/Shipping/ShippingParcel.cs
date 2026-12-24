namespace PiranhaCommerce.Ecommerce;

/// <summary>What is being sent and where.</summary>
/// <param name="ShippingMethodId">The method being priced, for a provider that keeps settings per method.</param>
/// <param name="CountryCode">Two letters, upper case.</param>
/// <param name="PostalCode">As the buyer typed it; null when not given yet.</param>
/// <param name="WeightGrams">The whole parcel: each product's weight times its quantity (a product with no weight counts as nothing).</param>
/// <param name="Currency">The shop's currency, which the price is in.</param>
public sealed record ShippingParcel(
    Guid ShippingMethodId, string CountryCode, string? PostalCode, long WeightGrams, IReadOnlyList<ShippingParcelLine> Lines, string Currency);
