using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Catalog;

public interface IStockLocationService
{
    Task<IReadOnlyList<StockLocationDto>> ListAsync(CancellationToken ct = default);
    Task<StockLocationDto?> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Adds a location inside another (the root when none is named). A duplicate code (case-insensitive) is a
    /// <see cref="PiranhaCommerceConflictException"/>.
    /// </summary>
    [RequiresPermission(Permissions.StockAdjust)] // and held at every location
    Task<StockLocationDto> CreateAsync(StockLocationInput input, CancellationToken ct = default);

    /// <summary>
    /// Renames, moves, (de)activates, or says whether it holds stock; the code never changes. The root cannot be moved or deactivated, a
    /// location cannot go inside itself, an active one cannot sit inside an inactive one, and stock holding cannot be turned off while it
    /// still has stock or a transfer on the way. Null when not found.
    /// </summary>
    [RequiresPermission(Permissions.StockAdjust)]
    Task<StockLocationDto?> UpdateAsync(Guid id, StockLocationInput input, CancellationToken ct = default);
}
