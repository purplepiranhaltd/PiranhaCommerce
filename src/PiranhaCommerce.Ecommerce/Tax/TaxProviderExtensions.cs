using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace PiranhaCommerce.Ecommerce;

public static class TaxProviderExtensions
{
    /// <summary>Adds the shop's tax provider (scoped). A shop has exactly one.</summary>
    public static IServiceCollection AddTaxProvider<T>(this IServiceCollection services) where T : class, ITaxProvider
    {
        services.TryAddEnumerable(ServiceDescriptor.Scoped<ITaxProvider, T>());
        return services;
    }
}
