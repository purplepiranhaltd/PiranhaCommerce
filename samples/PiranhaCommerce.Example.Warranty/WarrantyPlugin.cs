using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Api;
using PiranhaCommerce.Catalog.Admin;
using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Core.Plugins;
using PiranhaCommerce.Data;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Example.Warranty;

/// <summary>Adds a warranty to products: data, API and an admin panel, all contributed through the public plugin contracts.</summary>
public sealed class WarrantyPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Example.Warranty", "Warranty (example)", "0.1.0", "Example plugin: product warranty terms.");

    public IReadOnlyList<IPiranhaCommercePlugin> Requires { get; } = [new CatalogAdminPlugin()];

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IModelContributor, WarrantyModel>();
        services.AddSingleton<IApiEndpointContributor, WarrantyEndpoints>();
        services.AddSingleton<IPermissionContributor, WarrantyPermissionContributor>();
        services.AddSingleton<IAdminSlotContributor, WarrantySlots>();
        services.AddScoped<IWarrantyService, WarrantyService>();
    }
}
