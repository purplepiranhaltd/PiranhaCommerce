using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace PiranhaCommerce.Ecommerce;

public static class ShippingRateProviderExtensions
{
    /// <summary>Adds a shipping rate provider (scoped). Each provider's <see cref="IShippingRateProvider.Key"/> must be different.</summary>
    public static IServiceCollection AddShippingRateProvider<T>(this IServiceCollection services) where T : class, IShippingRateProvider
    {
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IShippingRateProvider, T>());
        return services;
    }
}
