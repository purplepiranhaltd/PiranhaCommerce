using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Email;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Email.Outbox;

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
