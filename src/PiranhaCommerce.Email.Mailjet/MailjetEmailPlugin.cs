using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Email;
using PiranhaCommerce.Core.Plugins;

namespace PiranhaCommerce.Email.Mailjet;

/// <summary>
/// Sends each platform email as a Mailjet template: the words live in Mailjet, and the message is just a template id (chosen by the email's key) and the data.
/// Variables are sent as JSON, so a template can use the names listed for each email, and loops over lists such as an order's lines.
/// </summary>
public sealed class MailjetEmailPlugin : IPiranhaCommercePlugin
{
    public const string HttpClientName = "PiranhaCommerce.Email.Mailjet";

    public PluginInfo Info { get; } = new("PiranhaCommerce.Email.Mailjet", "Mailjet email", "0.1.0", "Sends platform email with Mailjet templates.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddOptions<MailjetEmailOptions>().BindConfiguration(MailjetEmailOptions.SectionName);
        services.AddHttpClient(HttpClientName).ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
        services.AddScoped<IEmailSender, MailjetEmailSender>();
        services.AddSingleton<PiranhaCommerce.Api.IApiEndpointContributor, MailjetTemplateEndpoints>();
    }
}
