namespace PiranhaCommerce.Ecommerce;

/// <summary>What is being sold and where it is going.</summary>
/// <param name="CountryCode">Two letters, upper case.</param>
/// <param name="PostalCode">As the buyer typed it; null when not given.</param>
/// <param name="CustomerId">The buyer's account, when signed in (for exemptions).</param>
/// <param name="Lines">One per product, ordered by product.</param>
/// <param name="ShippingAmount">What is charged for shipping, before tax.</param>
/// <param name="DefaultTaxClassId">The store's default class, which shipping is usually taxed as.</param>
public sealed record TaxRequest(
    string CountryCode, string? PostalCode, string Currency, Guid? CustomerId, IReadOnlyList<TaxRequestLine> Lines, decimal ShippingAmount, Guid DefaultTaxClassId)
{
    /// <summary>Whether two requests ask about the same sale.</summary>
    internal bool SameSaleAs(TaxRequest other) =>
        CountryCode == other.CountryCode && PostalCode == other.PostalCode && Currency == other.Currency && CustomerId == other.CustomerId
        && ShippingAmount == other.ShippingAmount && DefaultTaxClassId == other.DefaultTaxClassId && Lines.SequenceEqual(other.Lines);
}
