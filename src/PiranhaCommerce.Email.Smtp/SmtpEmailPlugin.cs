using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Email;
using PiranhaCommerce.Core.Plugins;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Email.Smtp;

/// <summary>Sends platform email through SMTP. Configure <see cref="SmtpEmailOptions"/>.</summary>
public sealed class SmtpEmailPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Email.Smtp", "SMTP email", "0.1.0", "Sends platform email through an SMTP server.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddOptions<SmtpEmailOptions>().BindConfiguration(SmtpEmailOptions.SectionName);
        // Registered after the core's do-nothing default, so this one is the sender. Scoped: it reads templates from the database.
        services.AddSingleton<IModelContributor, SmtpModelContributor>();
        services.AddScoped<ISmtpTemplateStore, EfSmtpTemplateStore>();
        services.AddScoped<IEmailTemplateService, EmailTemplateService>();
        services.AddSingleton<IApiEndpointContributor, EmailTemplateApiEndpoints>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
    }
}
