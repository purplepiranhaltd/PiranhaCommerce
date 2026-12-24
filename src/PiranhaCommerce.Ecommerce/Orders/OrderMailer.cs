using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Core.Email;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// Sends the emails that follow a change to an order (a parcel sent, a cancel, a refund). Always AFTER the change is committed, and a
/// failure here (the mail server is down) is logged without the address and never undoes or fails the change.
/// </summary>
internal sealed class OrderMailer(PiranhaCommerceDbContext db, IEmailSender email, IOptions<EcommerceOptions> options, ILogger<OrderMailer> logger)
{
    public Task ShippedAsync(Guid orderId, ShipmentDto parcel, CancellationToken ct) => TryAsync("shipment", orderId, async () =>
    {
        var order = await db.Set<Order>().AsNoTracking().Include(o => o.Lines).AsSplitQuery().FirstOrDefaultAsync(o => o.Id == orderId, ct);
        return order is null or { ErasedUtc: not null } ? null : OrderEmails.Shipped(order, parcel); // an erased order has no one to write to
    }, ct);

    public Task CancelledAsync(Guid orderId, CancellationToken ct) => TryAsync("cancellation", orderId, async () =>
    {
        var o = await db.Set<Order>().AsNoTracking().Where(x => x.Id == orderId).Select(x => new { x.Email, x.Number, x.Currency, x.Total, x.ErasedUtc }).FirstOrDefaultAsync(ct);
        if (o is null or { ErasedUtc: not null }) return null;
        var (paid, refunded) = await SumsAsync(orderId, ct);
        return OrderEmails.Cancelled(o.Email, o.Number, o.Currency, o.Total, paid, refunded);
    }, ct);

    public Task RefundedAsync(Guid orderId, decimal amount, CancellationToken ct) => TryAsync("refund", orderId, async () =>
    {
        var o = await db.Set<Order>().AsNoTracking().Where(x => x.Id == orderId).Select(x => new { x.Email, x.Number, x.Currency, x.Total, x.ErasedUtc }).FirstOrDefaultAsync(ct);
        if (o is null or { ErasedUtc: not null }) return null; // e.g. a late refund webhook for an order that has since been erased
        var (_, refunded) = await SumsAsync(orderId, ct);
        return OrderEmails.Refunded(o.Email, o.Number, o.Currency, amount, refunded, o.Total);
    }, ct);

    /// <summary>Tells the shop's alert address(es) about money that needs a person. Never throws: the webhook has already been answered.</summary>
    public async Task UnreconciledAsync(UnreconciledPayment p, CancellationToken ct)
    {
        var addresses = (options.Value.AlertEmail ?? "").Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (addresses.Length == 0) return;
        try
        {
            var number = await db.Set<Order>().AsNoTracking().Where(o => o.Id == p.OrderId).Select(o => (long?)o.Number).FirstOrDefaultAsync(ct);
            var variables = new Dictionary<string, object?>
            {
                ["provider"] = p.Provider, ["kind"] = p.Kind.ToString(), ["amount"] = Money(p.Amount), ["currency"] = p.Currency,
                ["providerReference"] = p.Reference, ["orderReference"] = number is { } n ? OrderNumbers.Format(n) : null, ["reason"] = p.Reason,
            };
            foreach (var to in addresses.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try { await email.SendAsync(new EmailMessage(to, EcommerceEmailTemplates.UnreconciledPaymentAlert, variables), ct); }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception ex) { logger.LogWarning(ex, "The unreconciled payment alert could not be sent to one alert address."); } // not the address
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) { logger.LogWarning(ex, "The unreconciled payment alert could not be prepared."); }
    }

    /// <summary>Tells the shop a buyer has disputed a payment, because there is a deadline to answer by. Never throws.</summary>
    public async Task DisputeOpenedAsync(string provider, GatewayEvent e, CancellationToken ct)
    {
        var addresses = (options.Value.AlertEmail ?? "").Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (addresses.Length == 0) return;
        try
        {
            var number = await db.Set<Order>().AsNoTracking().Where(o => o.Id == e.OrderId).Select(o => (long?)o.Number).FirstOrDefaultAsync(ct);
            var variables = new Dictionary<string, object?>
            {
                ["provider"] = provider, ["orderReference"] = number is { } n ? OrderNumbers.Format(n) : null, ["amount"] = Money(e.Amount), ["currency"] = e.Currency,
                ["reason"] = e.Detail, ["respondBy"] = e.RespondBy?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), ["providerReference"] = e.Reference,
            };
            foreach (var to in addresses.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                try { await email.SendAsync(new EmailMessage(to, EcommerceEmailTemplates.DisputeOpened, variables), ct); }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception ex) { logger.LogWarning(ex, "The dispute alert could not be sent to one alert address."); }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex) { logger.LogWarning(ex, "The dispute alert could not be prepared."); }
    }

    /// <summary>Tells the shop a buyer wants to send goods back. Never throws.</summary>
    public async Task ReturnRequestedAsync(ReturnRequestDto r, CancellationToken ct)
    {
        var addresses = (options.Value.AlertEmail ?? "").Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (addresses.Length == 0) return;
        var variables = new Dictionary<string, object?>
        {
            ["orderReference"] = r.OrderReference, ["reason"] = r.Reason,
            ["lines"] = r.Lines.Select(l => (object?)new Dictionary<string, object?> { ["name"] = l.Name, ["sku"] = l.Sku, ["quantity"] = l.Quantity }).ToList(),
        };
        foreach (var to in addresses.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try { await email.SendAsync(new EmailMessage(to, EcommerceEmailTemplates.ReturnRequested, variables), ct); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex) { logger.LogWarning(ex, "The return request alert could not be sent to one alert address."); }
        }
    }

    /// <summary>Tells the buyer the answer to their request.</summary>
    public Task ReturnAnsweredAsync(ReturnRequestDto r, CancellationToken ct) => TryAsync("return answer", r.OrderId, async () =>
    {
        var o = await db.Set<Order>().AsNoTracking().Where(x => x.Id == r.OrderId).Select(x => new { x.Email, x.ErasedUtc }).FirstOrDefaultAsync(ct);
        if (o is null or { ErasedUtc: not null }) return null;
        return new EmailMessage(o.Email, EcommerceEmailTemplates.ReturnAnswered, new Dictionary<string, object?>
        {
            ["reference"] = r.OrderReference, ["email"] = o.Email, ["approved"] = r.Status == ReturnRequestStatus.Approved, ["note"] = r.ResponseNote,
            ["lines"] = r.Lines.Select(l => (object?)new Dictionary<string, object?> { ["name"] = l.Name, ["sku"] = l.Sku, ["quantity"] = l.Quantity }).ToList(),
        });
    }, ct);

    private static string Money(decimal v) => v.ToString("N2", CultureInfo.InvariantCulture);

    private async Task<(decimal Paid, decimal Refunded)> SumsAsync(Guid orderId, CancellationToken ct)
    {
        var totals = await db.Set<Payment>().AsNoTracking().Where(p => p.OrderId == orderId)
            .GroupBy(p => p.Kind).Select(g => new { Kind = g.Key, Sum = g.Sum(p => p.Amount) }).ToListAsync(ct);
        return (totals.Where(t => t.Kind == PaymentKind.Payment).Sum(t => t.Sum), totals.Where(t => t.Kind == PaymentKind.Refund).Sum(t => t.Sum));
    }

    private async Task TryAsync(string what, Guid orderId, Func<Task<EmailMessage?>> build, CancellationToken ct)
    {
        if (!options.Value.SendOrderUpdates) return;
        try
        {
            if (await build() is { } message) await email.SendAsync(message, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "The {What} email for order {OrderId} could not be sent.", what, orderId); // never the address
        }
    }
}
