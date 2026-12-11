using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Core.Plugins;

namespace PiranhaCommerce.Shipping.Manual.Admin;

/// <summary>
/// The page where staff set a manual method's rates. It has no menu entry of its own: the Shipping methods page links to it, through the
/// provider's <see cref="Ecommerce.IShippingRateProvider.SettingsPath"/>.
/// </summary>
public sealed class ManualShippingAdminPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Shipping.Manual.Admin", "Manual shipping rates Admin", "0.1.0", "Set manual shipping rates.");

    public IReadOnlyList<IPiranhaCommercePlugin> Requires { get; } = [new ManualShippingPlugin()];

    public void ConfigureServices(IServiceCollection services) =>
        services.AddSingleton(new AdminPageAssembly(typeof(ManualShippingAdminPlugin).Assembly));
}
