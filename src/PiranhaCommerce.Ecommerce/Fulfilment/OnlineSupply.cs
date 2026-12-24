using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal static class OnlineSupply
{
    /// <summary>
    /// The locations that supply online orders, most preferred first. Until the shop chooses, it is the one in
    /// <see cref="EcommerceOptions.StockLocationId"/>, or the default location.
    /// </summary>
    public static async Task<List<Guid>> LocationsAsync(PiranhaCommerceDbContext db, EcommerceOptions options, CancellationToken ct)
    {
        var chosen = await (from s in db.Set<SupplyLocation>().AsNoTracking()
                            join l in db.Set<StockLocation>().AsNoTracking() on s.LocationId equals l.Id
                            where l.Active && l.HoldsStock
                            orderby s.Rank
                            select s.LocationId).ToListAsync(ct);
        return chosen.Count > 0 ? chosen : [options.StockLocationId ?? StockLocations.DefaultId];
    }

    public static async Task<IOrderAllocationRule> RuleAsync(PiranhaCommerceDbContext db, IEnumerable<IOrderAllocationRule> rules, CancellationToken ct)
    {
        var key = await db.Set<SupplySettings>().AsNoTracking().Select(s => s.Rule).FirstOrDefaultAsync(ct);
        return rules.FirstOrDefault(r => r.Key == key) ?? rules.First(r => r.Key == PriorityAllocationRule.RuleKey);
    }

    /// <summary>Refuses an answer from a rule that would take the wrong amount, or take it from the wrong place.</summary>
    public static void Check(AllocationRequest request, IReadOnlyList<AllocationShare> shares, string rule)
    {
        InvalidOperationException Bad(string what) => new($"The allocation rule \"{rule}\" {what}.");
        var lines = request.Lines.ToDictionary(l => l.LineId);
        var sources = request.Sources.ToDictionary(s => s.LocationId);
        if (shares.Any(s => s.Quantity <= 0 || !lines.ContainsKey(s.LineId) || !sources.ContainsKey(s.LocationId))) throw Bad("named a line, location or quantity it was not offered");
        if (shares.Select(s => (s.LineId, s.LocationId)).Distinct().Count() != shares.Count) throw Bad("listed a line twice at one location");
        if (request.Lines.Any(l => shares.Where(s => s.LineId == l.LineId).Sum(s => s.Quantity) != l.Quantity)) throw Bad("did not give each line exactly its quantity");
        if (shares.GroupBy(s => (s.LocationId, lines[s.LineId].ProductId)).Any(g => g.Sum(s => s.Quantity) > sources[g.Key.LocationId].Available.GetValueOrDefault(g.Key.ProductId)))
            throw Bad("took more than a location has");
    }

    /// <summary>
    /// What was taken from where for an order. An order placed before this was recorded is worked out from the stock ledger, which says
    /// where each product was taken from. These rows are new ones until <see cref="StoreAsync"/> saves them.
    /// </summary>
    public static async Task<List<OrderAllocation>> AllocationsAsync(PiranhaCommerceDbContext db, EcommerceOptions options, Guid orderId, CancellationToken ct)
    {
        var stored = await db.Set<OrderAllocation>().AsNoTracking().Where(a => a.OrderId == orderId).ToListAsync(ct);
        if (stored.Count > 0) return stored;

        var number = await db.Set<Order>().AsNoTracking().Where(o => o.Id == orderId).Select(o => o.Number).FirstAsync(ct);
        var reference = OrderNumbers.Format(number);
        var taken = (await db.Set<StockMovement>().AsNoTracking().Where(m => m.Reference == reference && m.Reason == "Order placed")
            .Select(m => new { m.ProductId, m.LocationId }).ToListAsync(ct)).GroupBy(m => m.ProductId).ToDictionary(g => g.Key, g => g.First().LocationId);
        var fallback = options.StockLocationId ?? StockLocations.DefaultId;
        return (await db.Set<OrderLine>().AsNoTracking().Where(l => l.OrderId == orderId).ToListAsync(ct))
            .Select(l => new OrderAllocation
            {
                OrderId = orderId, OrderLineId = l.Id, LocationId = taken.GetValueOrDefault(l.ProductId, fallback),
                Quantity = l.Quantity, QuantityShipped = l.QuantityShipped,
            }).ToList();
    }

    /// <summary>Saves allocations that were worked out, before they are changed. Call while holding the order's row.</summary>
    public static async Task<List<OrderAllocation>> StoreAsync(PiranhaCommerceDbContext db, EcommerceOptions options, Guid orderId, CancellationToken ct)
    {
        var rows = await AllocationsAsync(db, options, orderId, ct);
        if (!await db.Set<OrderAllocation>().AsNoTracking().AnyAsync(a => a.OrderId == orderId, ct))
        {
            db.AddRange(rows);
            await db.SaveChangesAsync(ct);
            foreach (var row in rows) db.Entry(row).State = EntityState.Detached;
        }
        return rows;
    }
}
