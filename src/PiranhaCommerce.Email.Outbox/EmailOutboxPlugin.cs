using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PiranhaCommerce.Core.Email;
using PiranhaCommerce.Core.Plugins;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Email.Outbox;

/// <summary>
/// Stores email and sends it in the background, retrying failures (after 1 minute, 5 minutes, 15 minutes, 1 hour and 3 hours by default). Add it AFTER your email plugin:
/// it takes over whichever <see cref="IEmailSender"/> is registered at that moment (added before it, the email plugin would replace the outbox and mail would go straight out) and uses it to do the sending, so callers keep using <see cref="IEmailSender"/>.
/// Delivery is at least once: if the host dies between sending and recording it, the email goes again.
/// </summary>
public sealed class EmailOutboxPlugin : IPiranhaCommercePlugin
{
    public const string TransportKey = "PiranhaCommerce.Email.Outbox.Transport";

    public PluginInfo Info { get; } = new("PiranhaCommerce.Email.Outbox", "Email outbox", "0.1.0", "Stores email and sends it in the background with retries.");

    public void ConfigureServices(IServiceCollection services)
    {
        // Core always registers a do-nothing sender first, so this finds one even when no email plugin was added (the outbox then stores nothing).
        var current = services.Last(d => d.ServiceType == typeof(IEmailSender) && !d.IsKeyedService);
        services.AddKeyed(current, TransportKey);
        services.AddSingleton<IModelContributor, EmailOutboxModelContributor>();
        services.AddOptions<EmailOutboxOptions>().BindConfiguration(EmailOutboxOptions.SectionName);
        services.AddScoped<IEmailOutboxDispatcher, EmailOutboxDispatcher>();
        services.AddScoped<IEmailOutboxAdminService, EmailOutboxAdminService>();
        services.AddSingleton<PiranhaCommerce.Api.IApiEndpointContributor, EmailOutboxApiEndpoints>();
        services.Replace(ServiceDescriptor.Scoped<IEmailSender, QueuedEmailSender>());
        services.AddHostedService<EmailOutboxService>();
    }
}
