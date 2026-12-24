namespace PiranhaCommerce.Core.Plugins;

internal sealed class PluginCatalog(PiranhaCommerceBuilder builder) : IPluginCatalog
{
    public IReadOnlyList<PluginInfo> Plugins => builder.Plugins.Select(p => p.Info).ToList();
}
