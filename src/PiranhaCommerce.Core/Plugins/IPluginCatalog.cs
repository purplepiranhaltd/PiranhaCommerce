namespace PiranhaCommerce.Core.Plugins;

/// <summary>Read-only view of the plugins registered in this application.</summary>
public interface IPluginCatalog
{
    IReadOnlyList<PluginInfo> Plugins { get; }
}
