using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Admin;

namespace PiranhaCommerce.Ecommerce.Admin;

internal sealed class UnreconciledBadge : IAdminBadgeProvider
{
    public string Key => "unreconciled";
    public Task<int> CountAsync(IServiceProvider services, CancellationToken ct = default) => services.GetRequiredService<IUnreconciledPaymentService>().OpenCountAsync(ct);
}
