using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Events;
using PiranhaCommerce.Core.Plugins;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Webhooks;

/// <summary>
/// Tells other systems when things happen. Services that publish events (orders, payments, shipments, returns, disputes) write them in the same
/// transaction as the change; this package then sends each one, signed, to every endpoint that asked for it, retrying failures. Install it by adding this plugin.
/// </summary>
public sealed class WebhookPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Webhooks", "Webhooks", "0.1.0", "Signed, retried HTTP notifications about orders, payments and more.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IModelContributor, WebhookModelContributor>();
        services.AddOptions<WebhookOptions>().BindConfiguration(WebhookOptions.SectionName);
        services.AddScoped<IEventPublisher, EventPublisher>();
        services.AddScoped<IWebhookService, WebhookService>();
        services.AddScoped<IWebhookDispatcher, WebhookDispatcher>();
        services.AddHttpClient(WebhookDispatcher.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(10))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false }); // a redirect is a failure, never followed
        services.AddHostedService<WebhookDispatchService>();
        services.AddSingleton<IApiEndpointContributor, WebhookApiEndpoints>();
    }
}
