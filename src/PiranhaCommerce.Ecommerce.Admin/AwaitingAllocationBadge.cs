using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Admin;

namespace PiranhaCommerce.Ecommerce.Admin;

internal sealed class AwaitingAllocationBadge : IAdminBadgeProvider
{
    public string Key => "awaiting-allocation";
    public Task<int> CountAsync(IServiceProvider services, CancellationToken ct = default) => services.GetRequiredService<IFulfilmentService>().AwaitingAllocationCountAsync(ct);
}
