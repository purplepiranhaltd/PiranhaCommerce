using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.DependencyInjection;
using PiranhaCommerce.Core.Email;
using PiranhaCommerce.Data;
using PiranhaCommerce.Email.Outbox;
using PiranhaCommerce.Email.Smtp;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>Email is stored first and sent in the background: a failure is retried, a hopeless one is given up on at once, and nothing sensitive is kept.</summary>
public class EmailOutboxTests(PiranhaCommerceFactory factory) : IClassFixture<PiranhaCommerceFactory>
{
    private sealed class Transport : IEmailSender
    {
        public readonly CapturingEmailSender Sent = new();
        public Exception? Throw { get; set; }
        public Task SendAsync(EmailMessage message, CancellationToken ct = default) => Throw is { } ex ? throw ex : Sent.SendAsync(message, ct);
    }

    private sealed class NotSetUp : IEmailSender, IConfigurableEmailSender
    {
        public bool IsConfigured => false;
        public Task SendAsync(EmailMessage message, CancellationToken ct = default) => throw new EmailNotDeliverableException("not set up");
    }

    private (WebApplicationFactory<Program> Host, Transport Real) Host(IEmailSender? transport = null)
    {
        var real = new Transport();
        var host = factory.WithWebHostBuilder(h => h.ConfigureTestServices(s =>
        {
            s.AddKeyedSingleton(EmailOutboxPlugin.TransportKey, transport ?? real);
            s.AddScoped<IEmailSender, QueuedEmailSender>(); // the real arrangement: callers get the queue
        }));
        return (host, real);
    }

    private static async Task<T> InScope<T>(WebApplicationFactory<Program> host, Func<IServiceProvider, Task<T>> work)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await work(scope.ServiceProvider);
    }

    private static Task Send(WebApplicationFactory<Program> host, EmailMessage m) => InScope(host, async sp => { await sp.GetRequiredService<IEmailSender>().SendAsync(m); return 0; });
    private static Task<EmailDispatchResult> Dispatch(WebApplicationFactory<Program> host) => InScope(host, sp => sp.GetRequiredService<IEmailOutboxDispatcher>().DispatchDueAsync());
    private static Task<EmailOutboxItem> Row(WebApplicationFactory<Program> host, string to) =>
        InScope(host, sp => sp.GetRequiredService<PiranhaCommerceDbContext>().Set<EmailOutboxItem>().AsNoTracking().FirstAsync(m => m.To == to));

    private static EmailMessage Confirmation(IServiceProvider sp, string to) =>
        new(to, "order.confirmation", sp.GetRequiredService<IEmailTemplateCatalog>().Find("order.confirmation")!.Samples);

    [Fact]
    public async Task Email_is_stored_then_sent_by_the_background_pass_with_its_data_intact()
    {
        var (host, real) = Host();
        var to = $"queued-{Guid.NewGuid():N}@example.com";
        var original = Confirmation(host.Services, to);
        await Send(host, original);

        Assert.Empty(real.Sent.To(to)); // stored, not sent
        Assert.Equal(EmailOutboxStatus.Pending, (await Row(host, to)).Status);

        await Dispatch(host);

        var sent = Assert.Single(real.Sent.To(to));
        var after = await Row(host, to);
        Assert.Equal(EmailOutboxStatus.Sent, after.Status);
        Assert.Equal("{}", after.VariablesJson); // a reset link must not be kept

        // The data came back as plain values, so the shipped wording renders exactly as it did when it was sent straight away.
        var wording = SmtpTemplateDefaults.Find("order.confirmation")!;
        Assert.Equal(await SmtpTemplateRenderer.RenderAsync(wording.TextBody, original.Variables, html: false), await SmtpTemplateRenderer.RenderAsync(wording.TextBody, sent.Variables, html: false));
        Assert.Contains("Blue mug", await SmtpTemplateRenderer.RenderAsync(wording.TextBody, sent.Variables, html: false)); // the lines loop still ran
    }

    [Fact]
    public async Task A_failed_send_is_tried_again_later_and_then_goes()
    {
        var (host, real) = Host();
        var to = $"retry-{Guid.NewGuid():N}@example.com";
        real.Throw = new InvalidOperationException("The mail server is down.");
        await Send(host, Confirmation(host.Services, to));

        Assert.True((await Dispatch(host)).Retrying >= 1);
        var waiting = await Row(host, to);
        Assert.Equal((EmailOutboxStatus.Pending, 1), (waiting.Status, waiting.Attempts));
        Assert.True(waiting.NextAttemptUtc > DateTimeOffset.UtcNow);
        Assert.NotEqual("{}", waiting.VariablesJson); // still needed

        await Dispatch(host); // not due yet, so this changes nothing
        Assert.Equal(1, (await Row(host, to)).Attempts);

        real.Throw = null;
        await InScope(host, async sp => await sp.GetRequiredService<PiranhaCommerceDbContext>().Set<EmailOutboxItem>().Where(m => m.To == to)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.NextAttemptUtc, DateTimeOffset.UtcNow.AddSeconds(-1))));
        await Dispatch(host);

        Assert.Single(real.Sent.To(to));
        Assert.Equal(EmailOutboxStatus.Sent, (await Row(host, to)).Status);
    }

    [Fact]
    public async Task A_send_that_can_never_work_is_given_up_on_at_once()
    {
        var (host, real) = Host();
        var to = $"never-{Guid.NewGuid():N}@example.com";
        real.Throw = new EmailNotDeliverableException("There is no template.");
        await Send(host, Confirmation(host.Services, to));

        Assert.True((await Dispatch(host)).GaveUp >= 1);
        var row = await Row(host, to);
        Assert.Equal((EmailOutboxStatus.Failed, 1), (row.Status, row.Attempts));
        Assert.NotEqual("{}", row.VariablesJson); // kept for a while, so staff can send it again
        Assert.Contains("no template", row.LastError);
    }

    [Fact]
    public async Task Staff_can_send_a_failed_email_again_until_its_data_is_removed()
    {
        var (host, real) = Host();
        var to = $"again-{Guid.NewGuid():N}@example.com";
        real.Throw = new EmailNotDeliverableException("not set up");
        await Send(host, Confirmation(host.Services, to));
        await Dispatch(host);
        var failed = await Row(host, to);
        Assert.Equal(EmailOutboxStatus.Failed, failed.Status);

        var listed = await InScope(host, sp => sp.GetRequiredService<IEmailOutboxAdminService>().ListAsync(EmailOutboxStatus.Failed, 1, 100));
        Assert.Contains(listed.Items, i => i.Id == failed.Id && i.CanSendAgain);

        real.Throw = null;
        var again = await InScope(host, sp => sp.GetRequiredService<IEmailOutboxAdminService>().SendAgainAsync(failed.Id));
        Assert.Equal(("Pending", 0), (again!.Status, again.Attempts));
        await Assert.ThrowsAsync<PiranhaCommerce.Core.Validation.PiranhaCommerceConflictException>(() => InScope(host, sp => sp.GetRequiredService<IEmailOutboxAdminService>().SendAgainAsync(failed.Id))); // no longer failed
        await Dispatch(host);
        Assert.Single(real.Sent.To(to));

        // An email that failed long ago has lost its data, and cannot be sent again.
        real.Throw = new EmailNotDeliverableException("not set up");
        var old = $"stale-{Guid.NewGuid():N}@example.com";
        await Send(host, Confirmation(host.Services, old));
        await Dispatch(host);
        await InScope(host, async sp => await sp.GetRequiredService<PiranhaCommerceDbContext>().Set<EmailOutboxItem>().Where(m => m.To == old)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.CreatedUtc, DateTimeOffset.UtcNow.AddDays(-5))));
        await InScope(host, sp => sp.GetRequiredService<IEmailOutboxDispatcher>().PurgeAsync());
        var stale = await Row(host, old);
        Assert.Equal("{}", stale.VariablesJson);
        await Assert.ThrowsAsync<PiranhaCommerce.Core.Validation.PiranhaCommerceConflictException>(() => InScope(host, sp => sp.GetRequiredService<IEmailOutboxAdminService>().SendAgainAsync(stale.Id)));
        Assert.True(await InScope(host, sp => sp.GetRequiredService<IEmailOutboxAdminService>().DeleteAsync(stale.Id)));
    }

    [Fact]
    public async Task The_api_lists_stored_email_for_staff_and_nobody_else()
    {
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/v1/email/outbox")).StatusCode);
        var staff = await factory.CreateAuthenticatedApiClientAsync();
        Assert.Equal(System.Net.HttpStatusCode.OK, (await staff.GetAsync("/api/v1/email/outbox?status=Failed")).StatusCode);
    }

    [Fact]
    public async Task After_the_last_try_the_email_is_given_up_on()
    {
        var (host, real) = Host();
        var to = $"tired-{Guid.NewGuid():N}@example.com";
        real.Throw = new InvalidOperationException("down");
        await Send(host, Confirmation(host.Services, to));
        for (var i = 0; i < 5; i++)
        {
            await InScope(host, async sp => await sp.GetRequiredService<PiranhaCommerceDbContext>().Set<EmailOutboxItem>().Where(m => m.To == to)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.NextAttemptUtc, DateTimeOffset.UtcNow.AddSeconds(-1))));
            await Dispatch(host);
        }
        var row = await Row(host, to);
        Assert.Equal((EmailOutboxStatus.Failed, 5), (row.Status, row.Attempts));
    }

    [Fact]
    public async Task Old_finished_email_is_purged_and_waiting_email_is_not()
    {
        var (host, real) = Host();
        var done = $"old-{Guid.NewGuid():N}@example.com";
        var waiting = $"wait-{Guid.NewGuid():N}@example.com";
        await Send(host, Confirmation(host.Services, done));
        await Dispatch(host);
        real.Throw = new InvalidOperationException("down");
        await Send(host, Confirmation(host.Services, waiting));
        await InScope(host, async sp => await sp.GetRequiredService<PiranhaCommerceDbContext>().Set<EmailOutboxItem>().ExecuteUpdateAsync(s => s.SetProperty(m => m.CreatedUtc, DateTimeOffset.UtcNow.AddDays(-60))));

        Assert.True(await InScope(host, sp => sp.GetRequiredService<IEmailOutboxDispatcher>().PurgeAsync()) >= 1);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Row(host, done));
        Assert.Equal(EmailOutboxStatus.Pending, (await Row(host, waiting)).Status);
    }

    [Fact]
    public async Task A_sender_that_is_not_set_up_fails_straight_away_as_before_and_nothing_is_stored()
    {
        var (host, _) = Host(new NotSetUp());
        var to = $"unset-{Guid.NewGuid():N}@example.com";
        await Assert.ThrowsAsync<EmailNotDeliverableException>(() => Send(host, Confirmation(host.Services, to)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Row(host, to));
    }

    [Fact]
    public async Task An_address_that_can_never_deliver_is_not_stored()
    {
        var (host, _) = Host();
        await Send(host, Confirmation(host.Services, "erased@erased.invalid"));
        Assert.False(await InScope(host, sp => sp.GetRequiredService<PiranhaCommerceDbContext>().Set<EmailOutboxItem>().AnyAsync(m => m.To == "erased@erased.invalid")));
    }
}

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
