using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;
using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

// Where online orders take their stock from: which locations supply them, the rule that shares an order between those locations,
// and the record of what was taken from where.

/// <summary>A location that supplies online orders. A lower <see cref="Rank"/> is preferred.</summary>
public class SupplyLocation
{
    public Guid LocationId { get; set; }
    public int Rank { get; set; }
}

/// <summary>The shop's choices about supplying orders. At most one row.</summary>
public class SupplySettings
{
    public int Id { get; set; }
    public required string Rule { get; set; }

    /// <summary>Staff who fulfil orders at a location may answer buyers' return requests for the items that location supplies. Off: only whole-business staff.</summary>
    public bool LocationsAnswerReturnRequests { get; set; }
}

/// <summary>How much of one order line was taken from one location, and how much of that has been sent.</summary>
public class OrderAllocation : Entity
{
    public Guid OrderId { get; set; }
    public Guid OrderLineId { get; set; }
    public Guid LocationId { get; set; }
    public int Quantity { get; set; }
    public int QuantityShipped { get; set; }
}

// ---- The rule --------------------------------------------------------------------------------------------------------------

public sealed record AllocationLine(Guid LineId, Guid ProductId, int Quantity);

/// <summary>A supplying location and what it has of each product being ordered.</summary>
/// <param name="Postcode">Where the location is, when it has said.</param>
public sealed record AllocationSource(Guid LocationId, IReadOnlyDictionary<Guid, int> Available, string? Postcode = null);

/// <param name="ShipTo">Where the parcel is going, for a rule that cares.</param>
/// <param name="Lines">What was ordered.</param>
/// <param name="Sources">The supplying locations, most preferred first.</param>
/// <param name="Prepared">What the rule's own <see cref="IOrderAllocationRule.PrepareAsync"/> returned.</param>
public sealed record AllocationRequest(AddressInput ShipTo, IReadOnlyList<AllocationLine> Lines, IReadOnlyList<AllocationSource> Sources, object? Prepared = null);

public sealed record AllocationShare(Guid LineId, Guid LocationId, int Quantity);

/// <summary>
/// Decides which locations supply an order. Register more with <c>services.AddSingleton&lt;IOrderAllocationRule, T&gt;()</c>; the shop chooses
/// one by <see cref="Key"/> under Orders, then Online supply. What a rule returns is checked: it must give each line exactly its quantity,
/// from the sources offered and within what they have.
/// </summary>
public interface IOrderAllocationRule
{
    string Key { get; }
    string Title { get; }
    string Description { get; }

    /// <summary>True when what the rule chooses is only a proposal: nothing is sent until staff have confirmed or changed it.</summary>
    bool NeedsConfirmation => false;

    /// <summary>
    /// Called before the order is placed, outside the database transaction, for a rule that has to ask somewhere else (a map or postcode
    /// service) before it can choose. What it returns comes back as <see cref="AllocationRequest.Prepared"/>. It must not fail the order:
    /// return null when there is nothing to offer. Only the chosen rule is asked.
    /// </summary>
    Task<object?> PrepareAsync(AddressInput shipTo, IReadOnlyList<AllocationSource> sources, CancellationToken ct = default) => Task.FromResult<object?>(null);

    /// <summary>Null when the order cannot be supplied.</summary>
    Task<IReadOnlyList<AllocationShare>?> AllocateAsync(AllocationRequest request, CancellationToken ct = default);
}

/// <summary>As few locations as possible; between equal choices, the more preferred ones.</summary>
public sealed class PriorityAllocationRule : IOrderAllocationRule
{
    public const string RuleKey = "priority";

    // Above this many sources, trying every combination costs too much: they are simply used in order.
    private const int MostToCombine = 12;

    public string Key => RuleKey;
    public string Title => "Priority order";
    public string Description => "Send the whole order from the first location that has it all. If none does, use as few locations as possible, preferring those higher in the list.";

    public Task<IReadOnlyList<AllocationShare>?> AllocateAsync(AllocationRequest request, CancellationToken ct = default)
    {
        if (request.Sources.Count <= MostToCombine)
            for (var size = 1; size <= request.Sources.Count; size++)
                foreach (var chosen in Combinations(request.Sources.Count, size))
                    if (Fill(request.Lines, chosen.Select(i => request.Sources[i]).ToList()) is { } shares)
                        return Task.FromResult<IReadOnlyList<AllocationShare>?>(shares);
        return Task.FromResult<IReadOnlyList<AllocationShare>?>(request.Sources.Count > MostToCombine ? Fill(request.Lines, request.Sources) : null);
    }

    // Each line from these sources in order, splitting a line when one cannot give all of it. Null when together they are short.
    private static List<AllocationShare>? Fill(IReadOnlyList<AllocationLine> lines, IReadOnlyList<AllocationSource> sources)
    {
        var shares = new List<AllocationShare>();
        var taken = new Dictionary<(Guid, Guid), int>();
        foreach (var line in lines)
        {
            var wanted = line.Quantity;
            foreach (var source in sources)
            {
                var had = taken.GetValueOrDefault((source.LocationId, line.ProductId));
                var give = Math.Min(wanted, source.Available.GetValueOrDefault(line.ProductId) - had);
                if (give <= 0) continue;
                shares.Add(new(line.LineId, source.LocationId, give));
                taken[(source.LocationId, line.ProductId)] = had + give;
                if ((wanted -= give) == 0) break;
            }
            if (wanted > 0) return null;
        }
        return shares;
    }

    // In order of preference: {0}, {1}, ..., then {0,1}, {0,2}, ...
    private static IEnumerable<int[]> Combinations(int count, int size)
    {
        var chosen = Enumerable.Range(0, size).ToArray();
        while (true)
        {
            yield return chosen.ToArray();
            var i = size - 1;
            while (i >= 0 && chosen[i] == count - size + i) i--;
            if (i < 0) yield break;
            chosen[i]++;
            for (var j = i + 1; j < size; j++) chosen[j] = chosen[j - 1] + 1;
        }
    }
}

/// <summary>The priority rule's choice, held until staff confirm it or move it.</summary>
public sealed class StaffDecideAllocationRule : IOrderAllocationRule
{
    public const string RuleKey = "staff";
    private readonly PriorityAllocationRule _priority = new();

    public string Key => RuleKey;
    public string Title => "Staff decide";
    public string Description => "Stock is set aside by priority order when the order is placed, so it cannot be sold twice. Staff then confirm where it is sent from, or move it, before anything can be sent.";
    public bool NeedsConfirmation => true;

    public Task<IReadOnlyList<AllocationShare>?> AllocateAsync(AllocationRequest request, CancellationToken ct = default) => _priority.AllocateAsync(request, ct);
}

/// <summary>
/// Fewest locations first, as for priority order; between equal choices, the location nearest the buyer. The buyer's postcode (and nothing
/// else about them) is looked up through <see cref="IPostcodeLocator"/>. Where the destination is not in the UK, a postcode is not known, or the
/// lookup fails, locations are simply used in priority order.
/// </summary>
public sealed class NearestAllocationRule(IPostcodeLocator locator) : IOrderAllocationRule
{
    public const string RuleKey = "nearest";
    private readonly PriorityAllocationRule _priority = new();

    public string Key => RuleKey;
    public string Title => "Nearest to the customer";
    public string Description => "Send the whole order from one location if any has it all; if not, use as few as possible. Between equal choices, the location nearest the buyer's postcode wins, then the one higher in the list. The buyer's postcode (nothing else) is sent to a postcode service to find where it is. Without a UK postcode, or if the service does not answer, this is priority order.";

    private sealed record Points(IReadOnlyDictionary<Guid, GeoPoint> Suppliers, GeoPoint Buyer);

    public async Task<object?> PrepareAsync(AddressInput shipTo, IReadOnlyList<AllocationSource> sources, CancellationToken ct = default)
    {
        try
        {
            if (!string.Equals(shipTo.CountryCode?.Trim(), "GB", StringComparison.OrdinalIgnoreCase)) return null;
            if (PiranhaCommerce.Catalog.UkPostcode.Normalise(shipTo.PostalCode) is not { } postcode || await locator.LocateAsync(postcode, ct) is not { } buyer) return null;
            var suppliers = new Dictionary<Guid, GeoPoint>();
            foreach (var s in sources)
                if (s.Postcode is { } own && await locator.LocateAsync(own, ct) is { } point) suppliers[s.LocationId] = point;
            return suppliers.Count == 0 ? null : new Points(suppliers, buyer);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            return null; // a failing lookup never stops an order
        }
    }

    public Task<IReadOnlyList<AllocationShare>?> AllocateAsync(AllocationRequest request, CancellationToken ct = default)
    {
        if (request.Prepared is not Points points) return _priority.AllocateAsync(request, ct);
        // Nearest first; those whose place is not known follow, in their own order. The sort is stable, so ties keep the list's order.
        var ordered = request.Sources
            .OrderBy(s => points.Suppliers.TryGetValue(s.LocationId, out var at) ? at.KilometresTo(points.Buyer) : double.MaxValue)
            .ToList();
        return _priority.AllocateAsync(request with { Sources = ordered }, ct);
    }
}

// ---- Settings --------------------------------------------------------------------------------------------------------------

public sealed record AllocationRuleDto(string Key, string Title, string Description);

/// <param name="Rank">Position among those that supply (1 first); null when it does not.</param>
/// <param name="Postcode">Where the location is, when it has said.</param>
/// <param name="PostcodeFound">Only when the nearest rule is chosen and the location has a postcode: whether the postcode service knows it. Null when not checked.</param>
public sealed record SupplyLocationDto(Guid LocationId, string Code, string Name, int? Rank, string? Postcode = null, bool? PostcodeFound = null);

/// <param name="Locations">Every location that is active and holds stock; those that supply first, in order.</param>
/// <param name="LocationsAnswerReturnRequests">Staff at a location may answer return requests for the items it supplies.</param>
public sealed record OnlineSupplyDto(string Rule, IReadOnlyList<AllocationRuleDto> Rules, IReadOnlyList<SupplyLocationDto> Locations, bool LocationsAnswerReturnRequests = false);

/// <param name="LocationIds">The locations that supply online orders, most preferred first.</param>
/// <param name="Rule">The key of the rule to use; unchanged when left out.</param>
/// <param name="LocationsAnswerReturnRequests">Whether staff at a location may answer return requests for its items; unchanged when left out.</param>
public sealed record OnlineSupplyInput(IReadOnlyList<Guid> LocationIds, string? Rule = null, bool? LocationsAnswerReturnRequests = null);

public interface IOnlineSupplyService
{
    /// <summary>The settings, without asking anything outside (so any page may call it).</summary>
    Task<OnlineSupplyDto> GetAsync(CancellationToken ct = default);

    /// <summary>As <see cref="GetAsync"/>; with the nearest rule chosen it also asks the postcode service whether each supplying location's postcode is known.</summary>
    Task<OnlineSupplyDto> GetCheckedAsync(CancellationToken ct = default);

    [RequiresPermission(Permissions.SettingsManage)]
    Task<OnlineSupplyDto> SaveAsync(OnlineSupplyInput input, CancellationToken ct = default);
}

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

// ---- What the rest of the shop asks ---------------------------------------------------------------------------------------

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
