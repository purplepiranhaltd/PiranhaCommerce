using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace PiranhaCommerce.Ecommerce;

public static class PaymentGatewayExtensions
{
    /// <summary>Registers a gateway as both a payment provider (so it shows in the list and on payments) and a gateway (so it can start and confirm payments).</summary>
    public static IServiceCollection AddPaymentGateway<T>(this IServiceCollection services) where T : class, IPaymentGateway
    {
        services.TryAddSingleton<T>();
        services.AddSingleton<IPaymentGateway>(sp => sp.GetRequiredService<T>());
        services.AddSingleton<IPaymentProvider>(sp => sp.GetRequiredService<T>());
        if (typeof(IRefundingGateway).IsAssignableFrom(typeof(T))) services.AddSingleton<IRefundingGateway>(sp => (IRefundingGateway)(object)sp.GetRequiredService<T>());
        if (typeof(IDisputeEvidenceGateway).IsAssignableFrom(typeof(T))) services.AddSingleton<IDisputeEvidenceGateway>(sp => (IDisputeEvidenceGateway)(object)sp.GetRequiredService<T>());
        return services;
    }
}
