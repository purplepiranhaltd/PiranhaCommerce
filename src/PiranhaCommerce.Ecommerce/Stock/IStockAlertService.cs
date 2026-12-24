using PiranhaCommerce.Core.Paging;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

public interface IStockAlertService
{
    /// <summary>
    /// Records the request. Asking again changes nothing and still succeeds (so the answer never says whether an address was already known); asking again after being emailed asks afresh.
    /// Validation error when the product is unknown, not published, or has options (ask for a variant); conflict when it can be bought now, or the address already waits for too many products.
    /// </summary>
    Task SubscribeAsync(StockAlertInput input, Guid? customerId, CancellationToken ct = default);

    /// <summary>Removes the request the unsubscribe link belongs to. False for an unknown or used link.</summary>
    Task<bool> UnsubscribeAsync(string token, CancellationToken ct = default);

    /// <summary>Products people are waiting for, most wanted first.</summary>
    Task<IReadOnlyList<StockAlertDemandDto>> DemandAsync(CancellationToken ct = default);

    Task<PagedResult<StockAlertDto>> ListAsync(Guid? productId, int? page, int? pageSize, CancellationToken ct = default);
    [RequiresPermission(Permissions.CatalogEdit)]
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}
