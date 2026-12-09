using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// Which orders a member of staff may see and work on. Orders follow the stock: a person who holds orders.view at a location sees the
/// orders that location supplies, and one who holds orders.fulfil there sends, and puts back, only that location's items. Someone with
/// the permission at every location (an administrator, or a whole-business role) is not limited, and neither is work done by the shop
/// itself (the storefront, expiry, a till): only a signed-in member of staff is ever limited here.
/// </summary>
internal sealed class OrderAccess(StaffCaller caller, StaffPermissionService permissions, IOptions<EcommerceOptions> options, PiranhaCommerceDbContext db)
{
    private StaffAccess? _access;

    private async Task<StaffAccess?> AccessAsync(CancellationToken ct)
    {
        if (caller.UserId is not { } id) return null;
        return _access ??= await permissions.ForUserAsync(id, ct);
    }

    /// <summary>The locations whose orders the person sees, or null when they see all of them.</summary>
    public async Task<IReadOnlyList<Guid>?> VisibleLocationsAsync(CancellationToken ct)
    {
        if (await AccessAsync(ct) is not { } access || access.IsAdministrator || access.HasEverywhere(Permissions.OrdersView)) return null;
        return access.AtLocations.Where(x => x.Value.Contains(Permissions.OrdersView)).Select(x => x.Key).ToList();
    }

    /// <summary>
    /// Keeps the orders the person may see. An order is supplied by the locations it took stock from; one with nothing recorded (placed
    /// before locations took part, or with nothing to take) counts as supplied by where online orders took stock from before.
    /// </summary>
    public async Task<IQueryable<Order>> VisibleAsync(IQueryable<Order> orders, CancellationToken ct)
    {
        if (await VisibleLocationsAsync(ct) is not { } mine) return orders;
        var fallback = options.Value.StockLocationId ?? StockLocations.DefaultId;
        var fallbackIsMine = mine.Contains(fallback);
        var allocations = db.Set<OrderAllocation>().AsNoTracking();
        return orders.Where(o => allocations.Any(a => a.OrderId == o.Id && mine.Contains(a.LocationId))
            || (fallbackIsMine && !allocations.Any(a => a.OrderId == o.Id)));
    }

    /// <summary>True when the order exists and this person may see it. An order outside their area looks like one that does not exist.</summary>
    public async Task<bool> SeesAsync(Guid orderId, CancellationToken ct) =>
        await (await VisibleAsync(db.Set<Order>().AsNoTracking(), ct)).AnyAsync(o => o.Id == orderId, ct);

    /// <summary>Whether they may send, put back and move this location's items.</summary>
    public async Task<bool> MayFulfilAtAsync(Guid locationId, CancellationToken ct) =>
        await AccessAsync(ct) is not { } access || access.HasAt(Permissions.OrdersFulfil, locationId);

    /// <summary>Throws unless they may work on the items this location supplies.</summary>
    public async Task EnsureFulfilAtAsync(Guid locationId, CancellationToken ct)
    {
        if (!await MayFulfilAtAsync(locationId, ct))
            throw new PiranhaCommerceForbiddenException("You can only work on the items your own location supplies.");
    }

    /// <summary>Whether the shop lets staff at a location answer return requests for the items that location supplies.</summary>
    public async Task<bool> LocationsAnswerReturnRequestsAsync(CancellationToken ct) =>
        await db.Set<SupplySettings>().AsNoTracking().Select(s => s.LocationsAnswerReturnRequests).FirstOrDefaultAsync(ct);

    /// <summary>The locations they fulfil orders for, or null when it is every one.</summary>
    public async Task<IReadOnlySet<Guid>?> FulfilLocationsAsync(CancellationToken ct) =>
        await AccessAsync(ct) is not { } access || access.IsAdministrator || access.HasEverywhere(Permissions.OrdersFulfil)
            ? null
            : access.AtLocations.Where(x => x.Value.Contains(Permissions.OrdersFulfil)).Select(x => x.Key).ToHashSet();

    /// <summary>Whether they may do what concerns the whole order, such as cancelling it: they hold orders.fulfil at every location.</summary>
    public async Task<bool> FulfilsEverywhereAsync(CancellationToken ct) =>
        await AccessAsync(ct) is not { } access || access.HasEverywhere(Permissions.OrdersFulfil);
}
