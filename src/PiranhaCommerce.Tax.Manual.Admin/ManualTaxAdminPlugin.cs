using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Core.Plugins;

namespace PiranhaCommerce.Tax.Manual.Admin;

/// <summary>
/// The page where staff set the tax rates. It has no menu entry of its own: the Tax page links to it, through the provider's
/// <see cref="Ecommerce.ITaxProvider.SettingsPath"/>.
/// </summary>
public sealed class ManualTaxAdminPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Tax.Manual.Admin", "Manual tax rates Admin", "0.1.0", "Set tax rates.");

    public IReadOnlyList<IPiranhaCommercePlugin> Requires { get; } = [new ManualTaxPlugin()];

    public void ConfigureServices(IServiceCollection services) =>
        services.AddSingleton(new AdminPageAssembly(typeof(ManualTaxAdminPlugin).Assembly));
}
