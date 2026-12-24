using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Admin;

namespace PiranhaCommerce.Ecommerce.Admin;

internal sealed class DisputesBadge : IAdminBadgeProvider
{
    public string Key => "disputes";
    public Task<int> CountAsync(IServiceProvider services, CancellationToken ct = default) => services.GetRequiredService<IDisputeService>().OpenCountAsync(ct);
}
