using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Plugins;
using PiranhaCommerce.Data;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Tax.Manual;

// This package is also the worked example for writing a tax provider of your own. The parts, in the order you would write them:
//   1. Your own data (here, a rate per tax class per country), mapped by an IModelContributor. The host's migrations pick it up.
//   2. The provider: ITaxProvider, which answers "what tax is due on these amounts".
//   3. A service and API endpoints for staff to set it up, guarded by permissions.
//   4. A plugin class that registers them all (and, in PiranhaCommerce.Tax.Manual.Admin, an admin page).
// A provider that asks an outside service also implements PrepareAsync: see ITaxProvider.

/// <summary>Tax worked out from a table of rates per tax class and country. Add the admin package for its page.</summary>
public sealed class ManualTaxPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Tax.Manual", "Manual tax rates", "0.1.0", "Tax from your own table of rates.");

    public IReadOnlyList<IPiranhaCommercePlugin> Requires { get; } = [new EcommercePlugin()];

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IModelContributor, ManualTaxModelContributor>();
        services.AddTaxProvider<ManualTaxProvider>();
        services.AddScoped<ITaxClassUsage, ManualTaxClassUsage>();
        services.AddScoped<ITaxRateService, TaxRateService>();
        services.AddSingleton<IApiEndpointContributor, ManualTaxEndpoints>();
    }
}
