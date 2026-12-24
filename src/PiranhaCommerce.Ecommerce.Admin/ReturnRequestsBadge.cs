using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Admin;

namespace PiranhaCommerce.Ecommerce.Admin;

internal sealed class ReturnRequestsBadge : IAdminBadgeProvider
{
    public string Key => "return-requests";
    public Task<int> CountAsync(IServiceProvider services, CancellationToken ct = default) => services.GetRequiredService<IReturnRequestService>().WaitingCountAsync(ct);
}
