using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Admin;

namespace PiranhaCommerce.Catalog.Admin;

/// <summary>The number of transfers still in transit, shown beside the menu entry.</summary>
internal sealed class StockTransfersBadge : IAdminBadgeProvider
{
    public string Key => "stock-transfers";
    public Task<int> CountAsync(IServiceProvider services, CancellationToken ct = default) => services.GetRequiredService<IStockTransferService>().InTransitCountAsync(ct);
}
