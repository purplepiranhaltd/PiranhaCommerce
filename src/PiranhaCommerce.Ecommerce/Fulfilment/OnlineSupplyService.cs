using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class OnlineSupplyService(
    PiranhaCommerceDbContext db, IOptions<EcommerceOptions> options, IEnumerable<IOrderAllocationRule> rules, IPostcodeLocator locator, IAuditTrail? trail = null) : IOnlineSupplyService
{
    public Task<OnlineSupplyDto> GetAsync(CancellationToken ct = default) => ReadAsync(checkPostcodes: false, ct);

    public Task<OnlineSupplyDto> GetCheckedAsync(CancellationToken ct = default) => ReadAsync(checkPostcodes: true, ct);

    private async Task<OnlineSupplyDto> ReadAsync(bool checkPostcodes, CancellationToken ct)
    {
        var supplying = await OnlineSupply.LocationsAsync(db, options.Value, ct);
        var holding = await db.Set<StockLocation>().AsNoTracking().Where(l => l.Active && l.HoldsStock).OrderBy(l => l.Name).ToListAsync(ct);
        var rule = await OnlineSupply.RuleAsync(db, rules, ct);
        // With the nearest rule chosen, check that each supplying location's postcode is one the service knows, so a typo does not quietly
        // mean priority order for ever. Only then is anything sent out, and only the location's own postcode.
        var known = new Dictionary<Guid, bool>();
        if (checkPostcodes && rule.Key == NearestAllocationRule.RuleKey)
            foreach (var l in holding.Where(l => l.Postcode is not null && supplying.Contains(l.Id)))
                known[l.Id] = await SafeLocateAsync(l.Postcode!, ct);
        var locations = holding
            .Select(l => new SupplyLocationDto(l.Id, l.Code, l.Name, supplying.IndexOf(l.Id) is var i and >= 0 ? i + 1 : null, l.Postcode, known.TryGetValue(l.Id, out var ok) ? ok : null))
            .OrderBy(l => l.Rank ?? int.MaxValue).ThenBy(l => l.Name, StringComparer.OrdinalIgnoreCase).ToList();
        var answer = await db.Set<SupplySettings>().AsNoTracking().Select(s => s.LocationsAnswerReturnRequests).FirstOrDefaultAsync(ct);
        return new(rule.Key, rules.Select(r => new AllocationRuleDto(r.Key, r.Title, r.Description)).ToList(), locations, answer);
    }

    private async Task<bool> SafeLocateAsync(string postcode, CancellationToken ct)
    {
        try { return await locator.LocateAsync(postcode, ct) is not null; }
        catch (Exception) when (!ct.IsCancellationRequested) { return false; }
    }

    public async Task<OnlineSupplyDto> SaveAsync(OnlineSupplyInput input, CancellationToken ct = default)
    {
        var wanted = (input.LocationIds ?? []).ToList();
        if (wanted.Count == 0) throw new PiranhaCommerceValidationException("locationIds", "At least one location must supply online orders.");
        if (wanted.Distinct().Count() != wanted.Count) throw new PiranhaCommerceValidationException("locationIds", "List each location once.");
        if (await db.Set<StockLocation>().AsNoTracking().CountAsync(l => wanted.Contains(l.Id) && l.Active && l.HoldsStock, ct) != wanted.Count)
            throw new PiranhaCommerceValidationException("locationIds", "Each of them must exist, be active and hold stock.");
        if (input.Rule is not null && rules.All(r => r.Key != input.Rule))
            throw new PiranhaCommerceValidationException("rule", "There is no rule with that key.");

        var before = await DescribeAsync(ct);
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            await KeepWhereOpenOrdersCameFromAsync(ct);
            await db.Set<SupplyLocation>().ExecuteDeleteAsync(ct);
            for (var i = 0; i < wanted.Count; i++) db.Add(new SupplyLocation { LocationId = wanted[i], Rank = i + 1 });
            if (input.Rule is not null || input.LocationsAnswerReturnRequests is not null)
            {
                var settings = await db.Set<SupplySettings>().FirstOrDefaultAsync(ct);
                if (settings is null) db.Add(settings = new SupplySettings { Id = 1, Rule = input.Rule ?? (await OnlineSupply.RuleAsync(db, rules, ct)).Key });
                if (input.Rule is { } rule) settings.Rule = rule;
                if (input.LocationsAnswerReturnRequests is { } answer) settings.LocationsAnswerReturnRequests = answer;
            }
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        });
        var after = await DescribeAsync(ct);
        if (trail is not null && before != after)
        {
            await trail.RecordUpdateAsync("OnlineSupply", "1", "Online supply changed", [new AuditChange("Supply", before, after)], ct);
            await db.SaveChangesAsync(ct);
        }
        return await GetCheckedAsync(ct);
    }

    // Orders placed before allocations were kept would otherwise be invisible to the check that stops a location they hold stock at
    // from being closed, once it no longer supplies.
    private async Task KeepWhereOpenOrdersCameFromAsync(CancellationToken ct)
    {
        var unrecorded = await db.Set<Order>().AsNoTracking()
            .Where(o => (o.Stage == OrderStage.Placed || o.Stage == OrderStage.Processing) && !db.Set<OrderAllocation>().Any(a => a.OrderId == o.Id))
            .Select(o => o.Id).ToListAsync(ct);
        foreach (var id in unrecorded)
        {
            // Holding the row first, as shipping does, so the two cannot both record it.
            await db.Set<Order>().Where(o => o.Id == id).ExecuteUpdateAsync(s => s.SetProperty(o => o.UpdatedUtc, o => o.UpdatedUtc), ct);
            await OnlineSupply.StoreAsync(db, options.Value, id, ct);
        }
    }

    private async Task<string> DescribeAsync(CancellationToken ct)
    {
        var current = await ReadAsync(checkPostcodes: false, ct); // for the audit log: nothing is looked up
        return $"{current.Rule}: {string.Join(", ", current.Locations.Where(l => l.Rank is not null).Select(l => l.Code))}{(current.LocationsAnswerReturnRequests ? "; locations answer return requests" : "")}";
    }
}
