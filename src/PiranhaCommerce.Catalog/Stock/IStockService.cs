using PiranhaCommerce.Core.Paging;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Catalog;

public interface IStockService
{
    /// <summary>Null when the product does not exist. Quantity is the total over locations; zero for a product that never had stock.</summary>
    Task<StockLevelDto?> GetLevelAsync(Guid productId, CancellationToken ct = default);

    /// <summary>Newest first. Null when the product does not exist.</summary>
    Task<PagedResult<StockMovementDto>?> ListMovementsAsync(Guid productId, int? page, int? pageSize, CancellationToken ct = default);

    /// <summary>
    /// Atomically changes the level at a location and records the movement. Safe under concurrent callers and under
    /// transient-failure retries (a movement is never applied twice). Null when the product does not exist. Throws
    /// <see cref="PiranhaCommerceConflictException"/> when it would go below zero and <see cref="StockAdjustmentInput.AllowNegative"/> is false.
    /// </summary>
    [RequiresPermission(Permissions.StockAdjust)]
    Task<StockAdjustmentResult?> AdjustAsync(Guid productId, StockAdjustmentInput input, string? actor = null, CancellationToken ct = default);

    /// <summary>
    /// For callers that make stock part of a larger all-or-nothing operation (an order). Creates any missing level rows so
    /// <see cref="ApplyInTransactionAsync"/> can run inside the caller's transaction. Call it BEFORE opening that transaction.
    /// </summary>
    Task EnsureLevelsAsync(IEnumerable<Guid> productIds, Guid locationId, CancellationToken ct = default);

    /// <summary>
    /// Applies the changes (each at its own <see cref="StockChange.LocationId"/>, or else at <paramref name="locationId"/>) as part of a transaction the CALLER has opened on this same scope (it must run inside the
    /// caller's execution-strategy delegate). Records one movement per change; the caller's <c>SaveChangesAsync</c> saves them and the
    /// caller's commit makes them permanent. Throws <see cref="PiranhaCommerceConflictException"/> when a change would take stock below
    /// zero (<paramref name="allowNegative"/> false), which should roll the caller's transaction back.
    /// </summary>
    Task ApplyInTransactionAsync(IReadOnlyList<StockChange> changes, Guid locationId, bool allowNegative, string? actor, CancellationToken ct = default);

    /// <summary>
    /// Products with <paramref name="threshold"/> or less on hand in total (never-stocked products count as zero), lowest first, at most 1000. A product that comes in
    /// options is left out (its variants are the ones that sell). A validation error for a threshold outside 0 to 1,000,000.
    /// </summary>
    Task<IReadOnlyList<LowStockDto>> ListLowAsync(decimal threshold, CancellationToken ct = default);

    /// <summary>Every product/location currently below zero, most negative first. This is the "recount needed" report.</summary>
    Task<IReadOnlyList<NegativeStockDto>> ListNegativeAsync(CancellationToken ct = default);
}
