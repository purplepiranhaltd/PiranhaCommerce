using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Catalog.Admin;
using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Core.Plugins;

namespace PiranhaCommerce.Ecommerce.Admin;

/// <summary>Adds the "Online store" panel to the shared product edit page through an admin slot, and the order pages.</summary>
public sealed class EcommerceAdminPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new(
        "PiranhaCommerce.Ecommerce.Admin", "Ecommerce Admin", "0.1.0", "Online-store settings and orders in the admin.");

    // The panel lives on a Catalog.Admin page, so that page's plugin is a real requirement.
    public IReadOnlyList<IPiranhaCommercePlugin> Requires { get; } = [new EcommercePlugin(), new CatalogAdminPlugin()];

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton(new AdminPageAssembly(typeof(EcommerceAdminPlugin).Assembly));
        services.AddSingleton<IAdminMenuContributor, EcommerceAdminMenu>();
        services.AddSingleton<IAdminBadgeProvider, UnreconciledBadge>();
        services.AddSingleton<IAdminBadgeProvider, DisputesBadge>();
        services.AddSingleton<IAdminBadgeProvider, ReturnRequestsBadge>();
        services.AddSingleton<IAdminBadgeProvider, AwaitingAllocationBadge>();
        services.AddSingleton<IAdminSlotContributor, EcommerceSlotItems>();
    }
}
