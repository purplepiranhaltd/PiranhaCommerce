using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace PiranhaCommerce.Core.Files;

public static class FileStoreServiceCollectionExtensions
{
    /// <summary>Registers the defaults a storage or imaging package replaces by registering its own afterwards.</summary>
    public static IServiceCollection AddPiranhaCommerceFileDefaults(this IServiceCollection services)
    {
        services.TryAddSingleton<IFileStore, NoFileStore>();
        return services;
    }
}
