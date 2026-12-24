namespace PiranhaCommerce.Core.Plugins;

/// <param name="Id">Stable identifier; by convention the NuGet package id.</param>
public sealed record PluginInfo(string Id, string Name, string Version, string? Description = null);
