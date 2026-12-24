using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// What running sales do to a price. A product a sale covers costs its fixed sale price if it has one there, otherwise the sale's percentage off the
/// regular price (rounded to 2 places); with several sales the lowest wins; never more than the regular price. Group prices are worked out separately
/// from the regular price and the customer pays the lower of the two (they do not add together). Baskets, quotes, checkout and the price lookups all
/// go through <see cref="GroupPricing.EffectiveAsync"/>, which uses this, so they agree.
/// </summary>
internal static class SalePricing
{
    internal static SaleStatus StatusOf(bool enabled, DateTimeOffset starts, DateTimeOffset ends, DateTimeOffset now) =>
        !enabled ? SaleStatus.Off : now < starts ? SaleStatus.Scheduled : now >= ends ? SaleStatus.Ended : SaleStatus.Running;

    /// <summary>For each product a running sale lowers, its sale price and when that sale ends. Products at their regular price are left out.</summary>
    public static async Task<Dictionary<Guid, (decimal Price, DateTimeOffset EndsUtc)>> ActiveAsync(
        PiranhaCommerceDbContext db, IReadOnlyCollection<(Guid ProductId, decimal Price)> items, CancellationToken ct)
    {
        var result = new Dictionary<Guid, (decimal, DateTimeOffset)>();
        if (items.Count == 0) return result;
        var now = DateTimeOffset.UtcNow;
        var sales = await db.Set<Sale>().AsNoTracking().Where(s => s.Enabled && s.StartsUtc <= now && s.EndsUtc > now)
            .Select(s => new { s.Id, s.Percent, s.AllProducts, s.EndsUtc }).ToListAsync(ct);
        if (sales.Count == 0) return result;

        var saleIds = sales.Select(s => s.Id).ToList();
        var productIds = items.Select(i => i.ProductId).ToList();
        var named = (await db.Set<SaleProduct>().AsNoTracking().Where(p => saleIds.Contains(p.SaleId) && productIds.Contains(p.ProductId)).ToListAsync(ct))
            .ToDictionary(p => (p.SaleId, p.ProductId), p => p.Price);
        var saleCategories = (await db.Set<SaleCategory>().AsNoTracking().Where(c => saleIds.Contains(c.SaleId)).ToListAsync(ct))
            .GroupBy(c => c.SaleId).ToDictionary(g => g.Key, g => g.Select(c => c.CategoryId).ToHashSet());

        var parents = new Dictionary<Guid, Guid?>();
        var inCategories = new Dictionary<Guid, List<Guid>>();
        if (saleCategories.Count > 0)
        {
            parents = await db.Set<Category>().AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.ParentId, ct);
            inCategories = await ProductVariants.CategoriesAsync(db, productIds, ct);
        }

        foreach (var (productId, regular) in items)
        {
            decimal best = regular; DateTimeOffset? endsAt = null;
            foreach (var sale in sales)
            {
                decimal? candidate = null;
                if (named.TryGetValue((sale.Id, productId), out var fixedPrice))
                    candidate = fixedPrice ?? (sale.Percent > 0 ? GroupPricing.Percentage(regular, sale.Percent) : null);
                else if (sale.Percent > 0 && (sale.AllProducts || InCategory(inCategories.GetValueOrDefault(productId), saleCategories.GetValueOrDefault(sale.Id), parents)))
                    candidate = GroupPricing.Percentage(regular, sale.Percent);
                if (candidate is { } c && c < best) { best = c; endsAt = sale.EndsUtc; }
            }
            if (endsAt is { } e) result[productId] = (best, e);
        }
        return result;
    }

    /// <summary>True when one of the product's categories, or any category above it, is one the sale covers.</summary>
    private static bool InCategory(List<Guid>? productCategories, HashSet<Guid>? covered, Dictionary<Guid, Guid?> parents)
    {
        if (productCategories is null || covered is null) return false;
        foreach (var start in productCategories)
        {
            Guid? current = start;
            for (var depth = 0; current is { } c && depth < 64; depth++)
            {
                if (covered.Contains(c)) return true;
                current = parents.GetValueOrDefault(c);
            }
        }
        return false;
    }
}
