using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Files;
using PiranhaCommerce.Core.Plugins;

namespace PiranhaCommerce.Storage.LocalDisk;

/// <summary>Stores files on the local disk. Configure <see cref="LocalDiskOptions"/>.</summary>
public sealed class LocalDiskStoragePlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Storage.LocalDisk", "Local disk storage", "0.1.0", "Keeps uploaded files in a folder on the server.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddOptions<LocalDiskOptions>().BindConfiguration(LocalDiskOptions.SectionName);
        services.AddSingleton<IFileStore, LocalDiskFileStore>(); // registered after the core's refuse-everything default, so this is the store
    }
}
