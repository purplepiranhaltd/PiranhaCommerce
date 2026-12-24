using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Core.Plugins;

namespace PiranhaCommerce.Catalog.Admin;

/// <summary>Admin pages for the shared catalogue. Reference example of a plugin contributing admin pages.</summary>
public sealed class CatalogAdminPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Catalog.Admin", "Catalog Admin", "0.1.0", "Admin pages for products.");

    public IReadOnlyList<IPiranhaCommercePlugin> Requires { get; } = [new CatalogPlugin()];

    public void ConfigureServices(IServiceCollection services)
    {
        // Lets the admin router and endpoint mapping find this assembly's @page components.
        services.AddSingleton(new AdminPageAssembly(typeof(CatalogAdminPlugin).Assembly));
        services.AddSingleton<IAdminMenuContributor, CatalogAdminMenu>();
        services.AddSingleton<IAdminSlotContributor, CatalogSlotItems>();
        services.AddSingleton<IAdminBadgeProvider, StockTransfersBadge>();
    }
}
