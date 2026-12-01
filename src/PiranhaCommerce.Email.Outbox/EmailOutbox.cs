using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Core.Domain;
using PiranhaCommerce.Core.Email;
using PiranhaCommerce.Core.Plugins;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Email.Outbox;

public sealed class EmailOutboxOptions
{
    public const string SectionName = "PiranhaCommerce:Email:Outbox";

    /// <summary>How often the background sender looks for mail that is due, in seconds. 0 turns it off (mail is still stored, and sent when it is on again).</summary>
    public int PollSeconds { get; set; } = 10;

    /// <summary>Tries before an email is given up on and marked failed.</summary>
    public int MaxAttempts { get; set; } = 5;

    /// <summary>Sent and failed emails are deleted after this many days. Short on purpose: they name customers.</summary>
    public int RetentionDays { get; set; } = 14;

    /// <summary>A failed email keeps its data, so it can be sent again, for this many days. Then the data is emptied (the row stays until <see cref="RetentionDays"/>).</summary>
    public int FailedDataDays { get; set; } = 3;
}

public enum EmailOutboxStatus { Pending, Sent, Failed }

/// <summary>
/// One email waiting to be sent, or the record of one that was. <see cref="VariablesJson"/> can hold a password-reset link, so it is emptied the moment the
/// email is sent. A failed email keeps it for a few days so it can be sent again.
/// </summary>
public class EmailOutboxItem : Entity
{
    public required string To { get; set; }
    public required string TemplateKey { get; set; }
    public string VariablesJson { get; set; } = "{}";
    public EmailOutboxStatus Status { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset NextAttemptUtc { get; set; }

    /// <summary>While a sender is working on it, so another host does not send it too.</summary>
    public DateTimeOffset? LockedUntilUtc { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset? CompletedUtc { get; set; }
}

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

internal static class ServiceDescriptorCopy
{
    /// <summary>Registers the same implementation again under a key, so the original can still be reached once <see cref="IEmailSender"/> is replaced.</summary>
    public static void AddKeyed(this IServiceCollection services, ServiceDescriptor d, string key)
    {
        if (d.ImplementationInstance is { } instance) services.Add(new ServiceDescriptor(typeof(IEmailSender), key, instance));
        else if (d.ImplementationFactory is { } factory) services.Add(new ServiceDescriptor(typeof(IEmailSender), key, (sp, _) => factory(sp), d.Lifetime));
        else services.Add(new ServiceDescriptor(typeof(IEmailSender), key, d.ImplementationType!, d.Lifetime));
    }
}

internal sealed class EmailOutboxModelContributor : IModelContributor
{
    public void OnModelCreating(ModelBuilder b) => b.Entity<EmailOutboxItem>(e =>
    {
        e.ToTable("EmailOutbox", "email");
        e.Property(x => x.To).HasMaxLength(320).IsRequired();
        e.Property(x => x.TemplateKey).HasMaxLength(100).IsRequired();
        e.Property(x => x.VariablesJson).IsRequired();
        e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        e.Property(x => x.LastError).HasMaxLength(500);
        e.HasIndex(x => new { x.Status, x.NextAttemptUtc });
    });
}

/// <summary>
/// What callers get as <see cref="IEmailSender"/>. It stores the email and returns; it does not send. It uses a scope of its own, so saving it never saves
/// (or loses) changes the caller has not saved yet. When the real sender cannot send anyway (none installed, or not set up) it passes the call straight
/// through, so callers see the same failure as before and nothing piles up.
/// </summary>
public sealed class QueuedEmailSender(IServiceProvider services, IServiceScopeFactory scopes, TimeProvider? time = null) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var transport = services.GetRequiredKeyedService<IEmailSender>(EmailOutboxPlugin.TransportKey);
        if (transport is IConfigurableEmailSender { IsConfigured: false })
        {
            await transport.SendAsync(message, ct);
            return;
        }
        if (UndeliverableAddress.IsUndeliverable(message.To)) return;

        var now = (time ?? TimeProvider.System).GetUtcNow();
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PiranhaCommerceDbContext>();
        db.Add(new EmailOutboxItem
        {
            To = message.To, TemplateKey = message.TemplateKey, VariablesJson = JsonSerializer.Serialize(message.Variables ?? new Dictionary<string, object?>()),
            Status = EmailOutboxStatus.Pending, NextAttemptUtc = now, CreatedUtc = now,
        });
        await db.SaveChangesAsync(ct);
    }
}

public sealed record EmailDispatchResult(int Sent, int Retrying, int GaveUp);

public interface IEmailOutboxDispatcher
{
    /// <summary>One pass: sends the emails that are due and puts failed ones back for later or gives up on them. Safe to run at any time and from several hosts at once.</summary>
    Task<EmailDispatchResult> DispatchDueAsync(CancellationToken ct = default);

    /// <summary>Deletes finished emails older than the retention period. Returns how many.</summary>
    Task<int> PurgeAsync(CancellationToken ct = default);
}

public sealed class EmailOutboxDispatcher(PiranhaCommerceDbContext db, IServiceProvider services, IOptions<EmailOutboxOptions> options, ILogger<EmailOutboxDispatcher> logger, TimeProvider? time = null) : IEmailOutboxDispatcher
{
    private const int Batch = 50;
    private static readonly TimeSpan Lease = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan[] Backoff = [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15), TimeSpan.FromHours(1), TimeSpan.FromHours(3), TimeSpan.FromHours(6)];

    private DateTimeOffset Now => (time ?? TimeProvider.System).GetUtcNow();

    public async Task<EmailDispatchResult> DispatchDueAsync(CancellationToken ct = default)
    {
        int sent = 0, retrying = 0, gaveUp = 0;
        var now = Now;
        db.ChangeTracker.Clear();
        var ids = await db.Set<EmailOutboxItem>().AsNoTracking()
            .Where(m => m.Status == EmailOutboxStatus.Pending && m.NextAttemptUtc <= now && (m.LockedUntilUtc == null || m.LockedUntilUtc < now))
            .OrderBy(m => m.NextAttemptUtc).ThenBy(m => m.Id).Select(m => m.Id).Take(Batch).ToListAsync(ct);
        foreach (var id in ids)
        {
            // Take it with one conditional update, so another host does not send it as well.
            var lockedUntil = Now + Lease;
            var mine = await db.Set<EmailOutboxItem>()
                .Where(m => m.Id == id && m.Status == EmailOutboxStatus.Pending && m.NextAttemptUtc <= now && (m.LockedUntilUtc == null || m.LockedUntilUtc < now))
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.LockedUntilUtc, (DateTimeOffset?)lockedUntil), ct);
            if (mine == 0) continue;
            switch (await AttemptAsync(id, ct))
            {
                case EmailOutboxStatus.Sent: sent++; break;
                case EmailOutboxStatus.Failed: gaveUp++; break;
                default: retrying++; break;
            }
        }
        return new EmailDispatchResult(sent, retrying, gaveUp);
    }

    private async Task<EmailOutboxStatus> AttemptAsync(Guid id, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        var item = await db.Set<EmailOutboxItem>().AsNoTracking().FirstAsync(m => m.Id == id, ct);
        var attempts = item.Attempts + 1;
        string? error = null;
        var permanent = false;
        try
        {
            var transport = services.GetRequiredKeyedService<IEmailSender>(EmailOutboxPlugin.TransportKey);
            await transport.SendAsync(new EmailMessage(item.To, item.TemplateKey, FromJson(item.VariablesJson)), ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            permanent = ex is EmailNotDeliverableException;
            error = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message;
            // The exception is not logged whole: a provider's message can repeat the address.
            logger.LogWarning("An email ({TemplateKey}) could not be sent, try {Attempts}: {Error}", item.TemplateKey, attempts, error);
        }

        var finished = Now;
        if (error is null) return await FinishAsync(id, EmailOutboxStatus.Sent, attempts, null, finished, ct);
        if (permanent || attempts >= Math.Max(1, options.Value.MaxAttempts)) return await FinishAsync(id, EmailOutboxStatus.Failed, attempts, error, finished, ct);

        var next = finished + Backoff[Math.Min(attempts - 1, Backoff.Length - 1)];
        await db.Set<EmailOutboxItem>().Where(m => m.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Attempts, attempts).SetProperty(m => m.LastError, error).SetProperty(m => m.NextAttemptUtc, next).SetProperty(m => m.LockedUntilUtc, (DateTimeOffset?)null), ct);
        return EmailOutboxStatus.Pending;
    }

    /// <summary>Records the end of an email. A sent one has its data emptied (it may hold a reset link); a failed one keeps it for a while, to be sent again.</summary>
    private async Task<EmailOutboxStatus> FinishAsync(Guid id, EmailOutboxStatus status, int attempts, string? error, DateTimeOffset at, CancellationToken ct)
    {
        var row = db.Set<EmailOutboxItem>().Where(m => m.Id == id);
        // A sent email forgets its data in the same update; a failed one keeps it for a while, to be sent again.
        if (status == EmailOutboxStatus.Sent)
            await row.ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, status).SetProperty(m => m.Attempts, attempts).SetProperty(m => m.LastError, error)
                .SetProperty(m => m.CompletedUtc, (DateTimeOffset?)at).SetProperty(m => m.LockedUntilUtc, (DateTimeOffset?)null).SetProperty(m => m.VariablesJson, "{}"), ct);
        else
            await row.ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, status).SetProperty(m => m.Attempts, attempts).SetProperty(m => m.LastError, error)
                .SetProperty(m => m.CompletedUtc, (DateTimeOffset?)at).SetProperty(m => m.LockedUntilUtc, (DateTimeOffset?)null), ct);
        return status;
    }

    public async Task<int> PurgeAsync(CancellationToken ct = default)
    {
        var cutoff = Now.AddDays(-Math.Max(1, options.Value.RetentionDays));
        var dataCutoff = Now.AddDays(-Math.Max(1, options.Value.FailedDataDays));
        db.ChangeTracker.Clear();
        await db.Set<EmailOutboxItem>().Where(m => m.Status == EmailOutboxStatus.Failed && m.CreatedUtc < dataCutoff && m.VariablesJson != "{}").ExecuteUpdateAsync(s => s.SetProperty(m => m.VariablesJson, "{}"), ct);
        return await db.Set<EmailOutboxItem>().Where(m => m.Status != EmailOutboxStatus.Pending && m.CreatedUtc < cutoff).ExecuteDeleteAsync(ct);
    }

    /// <summary>
    /// Turns stored JSON back into the plain values a template expects (strings, whole numbers as <see cref="long"/>, decimals, booleans, null, lists and
    /// dictionaries), never <see cref="JsonElement"/>.
    /// </summary>
    public static IReadOnlyDictionary<string, object?> FromJson(string json)
    {
        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json);
        return doc.RootElement.ValueKind == JsonValueKind.Object ? (Dictionary<string, object?>)Plain(doc.RootElement)! : new Dictionary<string, object?>();
    }

    private static object? Plain(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.Object => e.EnumerateObject().ToDictionary(p => p.Name, p => Plain(p.Value)),
        JsonValueKind.Array => e.EnumerateArray().Select(Plain).ToList(),
        JsonValueKind.String => e.GetString(),
        JsonValueKind.Number => e.TryGetInt64(out var l) ? l : e.GetDecimal(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => null,
    };
}

/// <summary>Runs <see cref="IEmailOutboxDispatcher.DispatchDueAsync"/> every few seconds. Off when <see cref="EmailOutboxOptions.PollSeconds"/> is 0.</summary>
internal sealed class EmailOutboxService(IServiceScopeFactory scopes, IOptions<EmailOutboxOptions> options, ILogger<EmailOutboxService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken); // let the host finish starting (and migrations run) first
            var lastPurge = DateTimeOffset.MinValue;
            while (!stoppingToken.IsCancellationRequested)
            {
                var seconds = options.Value.PollSeconds;
                if (seconds > 0)
                {
                    try
                    {
                        await using var scope = scopes.CreateAsyncScope();
                        var dispatcher = scope.ServiceProvider.GetRequiredService<IEmailOutboxDispatcher>();
                        await dispatcher.DispatchDueAsync(stoppingToken);
                        if (DateTimeOffset.UtcNow - lastPurge > TimeSpan.FromHours(6)) { await dispatcher.PurgeAsync(stoppingToken); lastPurge = DateTimeOffset.UtcNow; }
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                    catch (Exception ex) { logger.LogWarning(ex, "Sending queued email failed; it will be tried again."); }
                }
                await Task.Delay(TimeSpan.FromSeconds(Math.Max(1, seconds)), stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { /* shutting down */ }
    }
}
