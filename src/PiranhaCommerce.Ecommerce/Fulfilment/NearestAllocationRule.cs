using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Customers;

namespace PiranhaCommerce.Ecommerce;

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
