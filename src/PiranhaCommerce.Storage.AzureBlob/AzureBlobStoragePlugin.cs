using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Files;
using PiranhaCommerce.Core.Plugins;

namespace PiranhaCommerce.Storage.AzureBlob;

/// <summary>Stores files in Azure Blob Storage. Configure <see cref="AzureBlobOptions"/>. Use instead of the local disk package, not with it.</summary>
public sealed class AzureBlobStoragePlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Storage.AzureBlob", "Azure Blob storage", "0.1.0", "Keeps uploaded files in an Azure storage container.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddOptions<AzureBlobOptions>().BindConfiguration(AzureBlobOptions.SectionName);
        services.AddSingleton<IFileStore, AzureBlobFileStore>(); // registered after the core's refuse-everything default, so this is the store
    }
}
