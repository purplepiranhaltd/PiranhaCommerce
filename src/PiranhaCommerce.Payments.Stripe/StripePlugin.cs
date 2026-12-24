using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Plugins;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Payments.Stripe;

/// <summary>Adds Stripe card payments. Requires the Ecommerce plugin; configure <see cref="StripeOptions"/>.</summary>
public sealed class StripePlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Payments.Stripe", "Stripe", "0.1.0", "Card payments through Stripe Checkout.");

    public IReadOnlyList<IPiranhaCommercePlugin> Requires { get; } = [new EcommercePlugin()];

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddOptions<StripeOptions>().BindConfiguration(StripeOptions.SectionName);
        services.AddHttpClient(StripeGateway.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(20));
        services.AddPaymentGateway<StripeGateway>();
    }
}
