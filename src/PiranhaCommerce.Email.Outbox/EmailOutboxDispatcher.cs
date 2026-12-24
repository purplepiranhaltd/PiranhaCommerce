using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Core.Email;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Email.Outbox;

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
