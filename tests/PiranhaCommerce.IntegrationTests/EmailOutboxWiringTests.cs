using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.DependencyInjection;
using PiranhaCommerce.Core.Email;
using PiranhaCommerce.Email.Outbox;
using PiranhaCommerce.Email.Smtp;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>The arrangement a host really gets, and every shipped email through the store and back.</summary>
public class EmailOutboxWiringTests(PiranhaCommerceFactory factory) : IClassFixture<PiranhaCommerceFactory>
{
    [Fact]
    public void The_plugin_makes_the_queue_the_sender_and_keeps_smtp_as_the_one_that_sends()
    {
        var services = new ServiceCollection();
        services.AddLogging().AddPiranhaCommerceCore().AddPlugin<SmtpEmailPlugin>().AddPlugin<EmailOutboxPlugin>();
        Assert.Equal(typeof(QueuedEmailSender), services.Last(d => d.ServiceType == typeof(IEmailSender) && !d.IsKeyedService).ImplementationType);
        Assert.Equal(typeof(SmtpEmailSender), services.Single(d => d.ServiceType == typeof(IEmailSender) && Equals(d.ServiceKey, EmailOutboxPlugin.TransportKey)).KeyedImplementationType);
    }

    [Fact]
    public async Task Every_shipped_email_renders_the_same_after_being_stored_and_loaded()
    {
        var catalog = factory.Services.GetRequiredService<IEmailTemplateCatalog>();
        Assert.NotEmpty(catalog.All);
        foreach (var template in catalog.All)
        {
            var wording = SmtpTemplateDefaults.Find(template.Key);
            if (wording is null) continue;
            var original = template.Samples;
            var loaded = EmailOutboxDispatcher.FromJson(System.Text.Json.JsonSerializer.Serialize(original));
            Assert.Equal(await SmtpTemplateRenderer.RenderAsync(wording.Subject, original, html: false), await SmtpTemplateRenderer.RenderAsync(wording.Subject, loaded, html: false));
            Assert.Equal(await SmtpTemplateRenderer.RenderAsync(wording.TextBody, original, html: false), await SmtpTemplateRenderer.RenderAsync(wording.TextBody, loaded, html: false));
            if (wording.HtmlBody is { } html) Assert.Equal(await SmtpTemplateRenderer.RenderAsync(html, original, html: true), await SmtpTemplateRenderer.RenderAsync(html, loaded, html: true));
        }
    }
}
