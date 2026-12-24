using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Core.Paging;

namespace PiranhaCommerce.Catalog;

public interface IStockTransferService
{
    Task<PagedResult<StockTransferDto>> ListAsync(int? page, int? pageSize, StockTransferStatus? status, Guid? locationId, bool? discrepancies, CancellationToken ct = default);
    Task<StockTransferDto?> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>Everything in transit, per product and route.</summary>
    Task<IReadOnlyList<InTransitDto>> ListInTransitAsync(CancellationToken ct = default);

    /// <summary>
    /// Sends stock: it leaves the sending location now (refused when there is not enough there) and is in transit until received. The caller must be
    /// allowed to act at the sending location.
    /// </summary>
    [RequiresPermission(Permissions.StockTransfer)]
    Task<StockTransferDto> SendAsync(StockTransferInput input, StockActor actor, CancellationToken ct = default);

    /// <summary>
    /// Receives an in-transit transfer at its destination: what arrived joins that location's stock. The caller must be allowed to act there and,
    /// unless <see cref="StockOptions.AllowSameUserToReceive"/> is set, must not be the person who sent it. Null when it does not exist; conflict when it is no longer in transit.
    /// </summary>
    [RequiresPermission(Permissions.StockTransfer)]
    Task<StockTransferDto?> ReceiveAsync(Guid id, StockTransferReceiveInput input, StockActor actor, CancellationToken ct = default);

    /// <summary>Cancels a transfer still in transit: the stock goes back to the sending location. Allowed at either end.</summary>
    [RequiresPermission(Permissions.StockTransfer)]
    Task<StockTransferDto?> CancelAsync(Guid id, StockActor actor, CancellationToken ct = default);

    /// <summary>How many transfers are still in transit (for the menu badge).</summary>
    Task<int> InTransitCountAsync(CancellationToken ct = default);
}
