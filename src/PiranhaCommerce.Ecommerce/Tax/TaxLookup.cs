using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal static class TaxLookup
{
    public static async Task<Guid> DefaultClassAsync(PiranhaCommerceDbContext db, CancellationToken ct)
    {
        var def = await db.Set<TaxClass>().AsNoTracking().Where(c => c.IsDefault).OrderBy(c => c.Id).Select(c => c.Id).FirstOrDefaultAsync(ct);
        return def == Guid.Empty ? TaxClasses.StandardId : def;
    }

    /// <summary>The tax class set on each product's online listing (missing or null: the default class).</summary>
    public static async Task<Dictionary<Guid, Guid?>> ClassesAsync(PiranhaCommerceDbContext db, IReadOnlyCollection<Guid> productIds, CancellationToken ct)
        => (await db.Set<ProductListing>().AsNoTracking().Where(l => productIds.Contains(l.ProductId))
            .Select(l => new { l.ProductId, l.TaxClassId }).ToListAsync(ct)).ToDictionary(l => l.ProductId, l => l.TaxClassId);

    /// <summary>
    /// The question for the tax provider. Its lines are ordered by product; <paramref name="order"/> says which of the given lines each one is,
    /// so the answer can be put back.
    /// </summary>
    public static async Task<(TaxRequest Request, int[] Order)> RequestAsync(PiranhaCommerceDbContext db, string countryCode, string? postalCode, string currency,
        Guid? customerId, IReadOnlyList<(Guid ProductId, int Quantity)> lines, PricedSale sale, CancellationToken ct)
    {
        var def = await DefaultClassAsync(db, ct);
        var classes = await ClassesAsync(db, lines.Select(l => l.ProductId).ToList(), ct);
        var order = Enumerable.Range(0, lines.Count).OrderBy(i => lines[i].ProductId).ToArray();
        var request = new TaxRequest(countryCode.Trim().ToUpperInvariant(), string.IsNullOrWhiteSpace(postalCode) ? null : postalCode.Trim(), currency.ToUpperInvariant(), customerId,
            order.Select(i => new TaxRequestLine(lines[i].ProductId, lines[i].Quantity, classes.GetValueOrDefault(lines[i].ProductId) ?? def, sale.LineAmounts[i])).ToList(),
            sale.Shipping, def);
        return (request, order);
    }

    /// <summary>The provider's answer with its lines back in the order the sale has them.</summary>
    public static TaxResult Restore(TaxResult result, int[] order)
    {
        var lines = new TaxedAmount[order.Length];
        for (var i = 0; i < order.Length; i++) lines[order[i]] = result.Lines[i];
        return result with { Lines = lines };
    }
}
