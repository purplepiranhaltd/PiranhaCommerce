using Microsoft.Extensions.Options;
using PiranhaCommerce.Catalog;

namespace PiranhaCommerce.Ecommerce;

/// <summary>The location online orders take stock from must go on holding stock.</summary>
internal sealed class OnlineStockLocationGuard(IOptions<EcommerceOptions> options) : IStockLocationGuard
{
    public Task<string?> WhyNeededAsync(Guid locationId, CancellationToken ct = default) =>
        Task.FromResult(locationId == (options.Value.StockLocationId ?? StockLocations.DefaultId)
            ? "Online orders take their stock from here. Set PiranhaCommerce:Ecommerce:StockLocationId to another location first."
            : null);
}
