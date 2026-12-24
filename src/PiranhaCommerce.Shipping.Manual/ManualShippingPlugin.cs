using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Plugins;
using PiranhaCommerce.Data;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Shipping.Manual;

// This package is also the worked example for writing a shipping provider of your own. The parts, in the order you would write them:
//   1. Your own data (here, rate rows), mapped by an IModelContributor. The host's migrations pick it up.
//   2. The provider: IShippingRateProvider, which answers "what does this method cost for this parcel".
//   3. A service and API endpoints for staff to set it up, guarded by permissions.
//   4. A plugin class that registers them all (and, in PiranhaCommerce.Shipping.Manual.Admin, an admin page).
// A carrier that prices over the network also implements PrepareAsync: see IShippingRateProvider.

/// <summary>Manual shipping rates: a fixed price, or rates by destination, weight and basket value. Add the admin package for its pages.</summary>
public sealed class ManualShippingPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Shipping.Manual", "Manual shipping rates", "0.1.0", "Shipping priced from your own table of rates.");

    public IReadOnlyList<IPiranhaCommercePlugin> Requires { get; } = [new EcommercePlugin()];

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IModelContributor, ManualShippingModelContributor>();
        services.AddShippingRateProvider<ManualShippingRateProvider>();
        services.AddScoped<IShippingZoneUsage, ManualShippingZoneUsage>();
        services.AddScoped<IManualShippingRateService, ManualShippingRateService>();
        services.AddSingleton<IApiEndpointContributor, ManualShippingEndpoints>();
    }
}
