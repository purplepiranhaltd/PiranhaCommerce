using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// The one place that decides what a customer pays. Each group they belong to gives a price, from the most specific thing set: the fixed price for
/// that product; otherwise the group's percentage for a category the product is in (a category covers its sub-categories, the nearest one set wins,
/// and if the product is in several categories the largest percentage wins); otherwise the group's own percentage. The percentage comes off the
/// regular price and is rounded to 2 places. They pay the lowest of the groups' prices and the regular price, so a group can never make something
/// dearer. Baskets, quotes and checkout all use this, so they always agree.
/// </summary>
internal static class GroupPricing
{
    public static decimal Percentage(decimal price, decimal percent) => decimal.Round(price * (100m - percent) / 100m, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// The percentage a group's category discounts give a product in these categories: for each category the nearest one (itself, then its parent...)
    /// that has a discount, and the largest across the categories. Null when none of them has one.
    /// </summary>
    public static decimal? CategoryPercent(IEnumerable<Guid> productCategories, IReadOnlyDictionary<Guid, decimal> groupDiscounts, IReadOnlyDictionary<Guid, Guid?> parents)
    {
        decimal? best = null;
        foreach (var start in productCategories)
        {
            Guid? current = start;
            for (var depth = 0; current is { } c && depth < 64; depth++)
            {
                if (groupDiscounts.TryGetValue(c, out var pct)) { if (best is null || pct > best) best = pct; break; }
                current = parents.GetValueOrDefault(c);
            }
        }
        return best;
    }

    /// <summary>What the customer pays: the lowest of the regular price, any running sale's price, and what their groups give. A null customer gets the sale price at most.</summary>
    public static async Task<Dictionary<Guid, decimal>> EffectiveAsync(PiranhaCommerceDbContext db, Guid? customerId, IReadOnlyCollection<(Guid ProductId, decimal Price)> items, CancellationToken ct,
        IReadOnlyDictionary<Guid, int>? quantities = null)
    {
        var result = await ForGroupsAsync(db, customerId, items, ct);
        foreach (var (id, sale) in await SalePricing.ActiveAsync(db, items, ct))
            if (sale.Price < result[id]) result[id] = sale.Price;
        // A quantity break is one more price to choose from: they pay the lowest.
        if (quantities is not null)
        {
            var regular = new Dictionary<Guid, decimal>();
            foreach (var (id, price) in items) regular[id] = price;
            await PriceBreaks.ApplyAsync(db, customerId, regular, quantities, result, ct);
        }
        return result;
    }

    private static async Task<Dictionary<Guid, decimal>> ForGroupsAsync(PiranhaCommerceDbContext db, Guid? customerId, IReadOnlyCollection<(Guid ProductId, decimal Price)> items, CancellationToken ct)
    {
        var result = new Dictionary<Guid, decimal>();
        foreach (var (id, price) in items) result[id] = price;
        if (customerId is not { } customer || result.Count == 0) return result;

        var groups = await (from m in db.Set<CustomerGroupMember>().AsNoTracking()
                            join g in db.Set<CustomerGroup>().AsNoTracking() on m.GroupId equals g.Id
                            where m.CustomerId == customer
                            select new { g.Id, g.DiscountPercent }).ToListAsync(ct);
        if (groups.Count == 0) return result;

        var groupIds = groups.Select(g => g.Id).ToList();
        var productIds = result.Keys.ToList();
        var fixedPrices = (await db.Set<GroupPrice>().AsNoTracking().Where(p => groupIds.Contains(p.GroupId) && productIds.Contains(p.ProductId)).ToListAsync(ct))
            .ToDictionary(p => (p.GroupId, p.ProductId), p => p.Price);

        // Category discounts are only looked up when this customer's groups have any.
        var discounts = (await db.Set<GroupCategoryDiscount>().AsNoTracking().Where(d => groupIds.Contains(d.GroupId)).ToListAsync(ct))
            .GroupBy(d => d.GroupId).ToDictionary(g => g.Key, g => g.ToDictionary(d => d.CategoryId, d => d.Percent));
        var parents = new Dictionary<Guid, Guid?>();
        var inCategories = new Dictionary<Guid, List<Guid>>();
        if (discounts.Count > 0)
        {
            parents = await db.Set<Category>().AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.ParentId, ct);
            inCategories = await ProductVariants.CategoriesAsync(db, productIds, ct);
        }

        foreach (var productId in productIds)
        {
            var regular = result[productId];
            var best = regular;
            foreach (var g in groups)
            {
                decimal candidate;
                if (fixedPrices.TryGetValue((g.Id, productId), out var fixedPrice)) candidate = fixedPrice;
                else
                {
                    var pct = discounts.TryGetValue(g.Id, out var gd) ? CategoryPercent(inCategories.GetValueOrDefault(productId) ?? [], gd, parents) ?? g.DiscountPercent : g.DiscountPercent;
                    candidate = pct > 0 ? Percentage(regular, pct) : regular;
                }
                if (candidate < best) best = candidate;
            }
            result[productId] = best;
        }
        return result;
    }
}
