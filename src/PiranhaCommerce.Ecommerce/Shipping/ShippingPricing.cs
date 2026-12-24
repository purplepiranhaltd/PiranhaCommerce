using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal static class ShippingPricing
{
    /// <summary>The parcel a basket makes: each line with its product's weight, and the total. A product with no weight set counts as nothing.</summary>
    public static async Task<ShippingParcel> ParcelAsync(PiranhaCommerceDbContext db, Guid methodId, string countryCode, string? postalCode,
        IReadOnlyCollection<(Guid ProductId, int Quantity)> lines, string currency, CancellationToken ct)
    {
        var ids = lines.Select(l => l.ProductId).ToList();
        var weights = (await db.Set<ProductListing>().AsNoTracking().Where(l => ids.Contains(l.ProductId) && l.WeightGrams != null)
            .Select(l => new { l.ProductId, l.WeightGrams }).ToListAsync(ct)).ToDictionary(x => x.ProductId, x => x.WeightGrams);
        var parcelLines = lines.Select(l => new ShippingParcelLine(l.ProductId, l.Quantity, weights.GetValueOrDefault(l.ProductId))).ToList();
        return new ShippingParcel(methodId, countryCode.Trim().ToUpperInvariant(), string.IsNullOrWhiteSpace(postalCode) ? null : postalCode.Trim(),
            parcelLines.Sum(l => (long)l.Quantity * (l.WeightGrams ?? 0)), parcelLines, currency.ToUpperInvariant());
    }
}
