using PiranhaCommerce.Core.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class GatewayService(
    PiranhaCommerceDbContext db, IEnumerable<IPaymentGateway> gateways, IPaymentService payments, OrderMailer mailer, ILogger<GatewayService> logger, IEventPublisher? events = null) : IGatewayService
{
    private IPaymentGateway? Find(string provider) =>
        gateways.FirstOrDefault(g => string.Equals(g.Name, provider?.Trim(), StringComparison.OrdinalIgnoreCase));

    public async Task<PaymentSessionDto?> StartAsync(Guid orderId, string provider, CancellationToken ct = default)
    {
        var gateway = Find(provider) ?? throw new PiranhaCommerceValidationException(nameof(StartPaymentInput.Provider), "That is not a payment gateway.");

        var order = await db.Set<Order>().AsNoTracking().Where(o => o.Id == orderId)
            .Select(o => new { o.Number, o.Total, o.Stage, o.Currency, o.Email }).FirstOrDefaultAsync(ct);
        if (order is null) return null;
        if (order.Stage == OrderStage.Cancelled) throw new PiranhaCommerceConflictException("A cancelled order cannot take payment.");

        var sums = await db.Set<Payment>().AsNoTracking().Where(p => p.OrderId == orderId)
            .GroupBy(p => p.Kind).Select(g => new { Kind = g.Key, Sum = g.Sum(p => p.Amount) }).ToListAsync(ct);
        var outstanding = order.Total - (sums.Where(s => s.Kind == PaymentKind.Payment).Sum(s => s.Sum) - sums.Where(s => s.Kind == PaymentKind.Refund).Sum(s => s.Sum));
        if (outstanding <= 0) throw new PiranhaCommerceConflictException("Nothing is owed on this order.");

        GatewaySession session;
        try { session = await gateway.StartAsync(new GatewayStartRequest(orderId, OrderNumbers.Format(order.Number), outstanding, order.Currency, order.Email), ct); }
        catch (GatewayException ex)
        {
            logger.LogError(ex, "Gateway {Gateway} could not start a payment for order {OrderId}: {Reason}", gateway.Name, orderId, ex.Message);
            throw new PiranhaCommerceConflictException("The payment service could not start this payment. Please try again shortly.");
        }
        return new PaymentSessionDto(gateway.Name, outstanding, order.Currency, session.RedirectUrl, session.ProviderReference);
    }

    public async Task<WebhookResultDto?> HandleWebhookAsync(string provider, GatewayWebhookRequest request, CancellationToken ct = default)
    {
        var gateway = Find(provider);
        if (gateway is null) return null;

        var events = await gateway.ReadWebhookAsync(request, ct); // throws on a bad signature
        int recorded = 0, already = 0, unreconciled = 0;

        foreach (var e in events)
        {
            var outcome = e.Kind switch
            {
                GatewayEventKind.DisputeOpened or GatewayEventKind.DisputeWon or GatewayEventKind.DisputeLost => await ApplyDisputeAsync(gateway, e, ct),
                GatewayEventKind.RefundFailed => await ApplyRefundFailedAsync(gateway, e, ct),
                _ => await BookEventAsync(gateway, e, $"Confirmed by {gateway.DisplayName}", $"gateway:{gateway.Name}", ct),
            };
            switch (outcome)
            {
                case BookOutcome.Recorded: recorded++; break;
                case BookOutcome.AlreadyRecorded: already++; break;
                default: unreconciled++; break;
            }
        }

        return new WebhookResultDto(recorded, already, unreconciled);
    }

    private enum BookOutcome { Recorded, AlreadyRecorded, Unreconciled }

    /// <summary>
    /// Books one confirmed gateway event: nothing when it is already booked (gateways replay), the unreconciled list when the money
    /// cannot be booked. Used for webhooks and for refunds the admin started, so both end in exactly the same record.
    /// </summary>
    private async Task<BookOutcome> BookEventAsync(IPaymentGateway gateway, GatewayEvent e, string note, string actor, CancellationToken ct)
    {
        // A replay of an event we have already recorded is the normal case (gateways retry): answer success, record nothing.
        if (await db.Set<Payment>().AsNoTracking().AnyAsync(p => p.Provider == gateway.Name && p.Reference == e.Reference, ct))
            return BookOutcome.AlreadyRecorded;

        // Money already on the unreconciled list and dealt with by a person is not listed or counted again when the gateway replays it.
        if (await db.Set<UnreconciledPayment>().AsNoTracking().AnyAsync(u => u.Provider == gateway.Name && u.Reference == e.Reference && u.ResolvedUtc != null, ct))
            return BookOutcome.AlreadyRecorded;

        try
        {
            await GatewayBooking.BookAsync(db, payments, gateway.Name, note, actor, e, ct);

            // A retry of something that was waiting on the list books it, and closes the list entry.
            var now = DateTimeOffset.UtcNow;
            await db.Set<UnreconciledPayment>().Where(u => u.Provider == gateway.Name && u.Reference == e.Reference && u.ResolvedUtc == null)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.ResolvedUtc, (DateTimeOffset?)now).SetProperty(u => u.Resolution, "Booked when the gateway sent it again."), ct);
            return BookOutcome.Recorded;
        }
        catch (Exception ex) when (ex is PiranhaCommerceConflictException or PiranhaCommerceValidationException)
        {
            // A simultaneous replay can win the race for the same reference: that is "already recorded", not a problem.
            if (await db.Set<Payment>().AsNoTracking().AnyAsync(p => p.Provider == gateway.Name && p.Reference == e.Reference, ct)) return BookOutcome.AlreadyRecorded;

            // The gateway says money moved but we cannot book it (order cancelled, over-paid, wrong currency, unknown order).
            // Answering an error would only make the gateway retry for days; so it goes on the unreconciled list for a person, and in the log.
            logger.LogError(ex, "Gateway {Gateway} confirmed a {Kind} of {Amount} {Currency} (reference {Reference}) for order {OrderId} that could not be recorded: {Reason}",
                gateway.Name, e.Kind, e.Amount, e.Currency, e.Reference, e.OrderId, ex.Message);
            await RememberAsync(gateway.Name, e, ex.Message, ct);
            return BookOutcome.Unreconciled;
        }
    }

    public async Task<RefundResultDto?> RefundAsync(Guid orderId, Guid paymentId, RefundStartInput input, string? actor = null, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        if (decimal.Round(input.Amount, 2) != input.Amount)
            throw new PiranhaCommerceValidationException(nameof(RefundStartInput.Amount), "Use at most two decimal places.");

        var order = await db.Set<Order>().AsNoTracking().Where(o => o.Id == orderId).Select(o => new { o.Currency }).FirstOrDefaultAsync(ct);
        if (order is null) return null;

        var payment = await db.Set<Payment>().AsNoTracking().FirstOrDefaultAsync(p => p.Id == paymentId && p.OrderId == orderId && p.Kind == PaymentKind.Payment, ct)
                      ?? throw new PiranhaCommerceValidationException("PaymentId", "That is not a payment on this order.");
        var gateway = gateways.OfType<IRefundingGateway>().FirstOrDefault(g => g.Name == payment.Provider);
        if (gateway is null || string.IsNullOrWhiteSpace(payment.Reference))
            throw new PiranhaCommerceValidationException("PaymentId", "That payment was not taken through a provider that can refund it. Record the refund you made yourself instead.");

        // Only what this provider took and has not already given back; the gateway enforces its own limit per payment as well.
        var sums = await db.Set<Payment>().AsNoTracking().Where(p => p.OrderId == orderId && p.Provider == gateway.Name)
            .GroupBy(p => p.Kind).Select(g => new { Kind = g.Key, Sum = g.Sum(p => p.Amount) }).ToListAsync(ct);
        var refundable = sums.Where(x => x.Kind == PaymentKind.Payment).Sum(x => x.Sum) - sums.Where(x => x.Kind == PaymentKind.Refund).Sum(x => x.Sum);
        if (input.Amount > refundable)
            throw new PiranhaCommerceConflictException($"That is more than can be refunded through {gateway.DisplayName}: {refundable:N2} {order.Currency} taken and not yet returned.");

        var key = string.IsNullOrWhiteSpace(input.IdempotencyKey) ? Guid.NewGuid().ToString("N") : input.IdempotencyKey.Trim();
        GatewayRefund result;
        try { result = await gateway.RefundAsync(new GatewayRefundRequest(orderId, payment.Reference!, input.Amount, order.Currency, $"{orderId:N}-{paymentId:N}-{input.Amount:0.00}-{key}"), ct); }
        catch (GatewayException ex)
        {
            logger.LogError(ex, "Gateway {Gateway} could not refund {Amount} on order {OrderId}: {Reason}", gateway.Name, input.Amount, orderId, ex.Message);
            throw new PiranhaCommerceConflictException("The payment service could not make this refund. Nothing has been refunded; check the payment in the provider's dashboard before trying again.");
        }

        // Still being processed: nothing is booked yet. Its webhook books it when it succeeds (and not at all if it fails).
        if (!result.Succeeded)
            return new RefundResultDto(gateway.Name, result.Reference, result.Status, result.Amount, result.Currency, "Pending");

        var outcome = await BookEventAsync(gateway,
            new GatewayEvent(GatewayEventKind.RefundConfirmed, orderId, result.Amount, result.Currency, result.Reference),
            $"Refunded through {gateway.DisplayName}", actor ?? $"gateway:{gateway.Name}", ct);
        return new RefundResultDto(gateway.Name, result.Reference, result.Status, result.Amount, result.Currency, outcome.ToString());
    }

    /// <summary>A bank dispute: recorded once when it opens (and the shop told, because there is a deadline), closed when it ends, and booked as a refund if it is lost.</summary>
    private async Task<BookOutcome> ApplyDisputeAsync(IPaymentGateway gateway, GatewayEvent e, CancellationToken ct)
    {
        var provider = gateway.Name;
        if (!await db.Set<Order>().AsNoTracking().AnyAsync(o => o.Id == e.OrderId, ct))
        {
            logger.LogError("Gateway {Gateway} reported a {Kind} (reference {Reference}) for order {OrderId}, which does not exist.", provider, e.Kind, e.Reference, e.OrderId);
            await RememberAsync(provider, e, "No such order.", ct);
            return BookOutcome.Unreconciled;
        }

        var now = DateTimeOffset.UtcNow;
        var existing = await db.Set<PaymentDispute>().AsNoTracking().Where(d => d.Provider == provider && d.Reference == e.Reference).Select(d => new { d.Id, d.Status }).FirstOrDefaultAsync(ct);
        var newStatus = e.Kind == GatewayEventKind.DisputeOpened ? DisputeStatus.Open : e.Kind == GatewayEventKind.DisputeWon ? DisputeStatus.Won : DisputeStatus.Lost;

        var opened = false;
        var changed = false;
        if (existing is null)
        {
            var dispute = new PaymentDispute
            {
                Provider = provider, Reference = UnreconciledPaymentService.Truncate(e.Reference, 200), OrderId = e.OrderId, Amount = e.Amount,
                Currency = UnreconciledPaymentService.Truncate(e.Currency ?? "", 3), Status = newStatus,
                Reason = e.Detail is null ? null : UnreconciledPaymentService.Truncate(e.Detail, 200), OpenedUtc = now, RespondByUtc = e.RespondBy,
                ClosedUtc = newStatus == DisputeStatus.Open ? null : now, Fee = e.Fee,
            };
            db.Add(dispute);
            events?.Publish(newStatus == DisputeStatus.Open ? EcommerceEvents.DisputeOpened : EcommerceEvents.DisputeClosed,
                new { disputeId = dispute.Id, orderId = e.OrderId, provider, providerReference = dispute.Reference, status = newStatus, amount = dispute.Amount, currency = dispute.Currency, respondBy = dispute.RespondByUtc });
            try { await db.SaveChangesAsync(ct); changed = true; opened = newStatus == DisputeStatus.Open; }
            catch (DbUpdateException) { db.ChangeTracker.Clear(); } // a simultaneous replay recorded it first
        }
        else if (newStatus != DisputeStatus.Open && existing.Status == DisputeStatus.Open)
        {
            // One conditional update: only an open dispute can close, and only once.
            // The change and its event are one transaction, so a closed dispute always has its event.
            changed = await db.Database.CreateExecutionStrategy().ExecuteInTransactionAsync(
                async token =>
                {
                    db.ChangeTracker.Clear();
                    var closed = await db.Set<PaymentDispute>().Where(d => d.Id == existing.Id && d.Status == DisputeStatus.Open)
                        .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, newStatus).SetProperty(d => d.ClosedUtc, (DateTimeOffset?)now), token) > 0;
                    if (closed && events is not null)
                    {
                        events.Publish(EcommerceEvents.DisputeClosed, new { disputeId = existing.Id, orderId = e.OrderId, provider, providerReference = e.Reference, status = newStatus });
                        await db.SaveChangesAsync(token);
                    }
                    return closed;
                },
                async token => await db.Set<PaymentDispute>().AsNoTracking().AnyAsync(d => d.Id == existing.Id && d.Status == newStatus, token),
                ct);
        }

        // The provider's fee can grow or be returned as the dispute goes on: keep the latest figure it gave.
        if (e.Fee is { } fee && existing is not null)
            await db.Set<PaymentDispute>().Where(d => d.Id == existing.Id).ExecuteUpdateAsync(s => s.SetProperty(d => d.Fee, (decimal?)fee), ct);

        // The shop must answer a new dispute by a deadline: it is the one thing worth an email.
        if (opened) await mailer.DisputeOpenedAsync(provider, e, ct);

        // A lost dispute is money gone back to the buyer. Booked like any refund (once, by its reference), and listed for a person if it cannot be.
        if (e.Kind == GatewayEventKind.DisputeLost)
        {
            var booked = await BookEventAsync(gateway, e, $"Lost dispute (chargeback) with {gateway.DisplayName}", $"gateway:{gateway.Name}", ct);
            return changed && booked == BookOutcome.AlreadyRecorded ? BookOutcome.Recorded : booked;
        }
        return changed ? BookOutcome.Recorded : BookOutcome.AlreadyRecorded;
    }

    /// <summary>A refund the shop started (or the provider began) could not be completed: the buyer has not been paid back. Nothing was booked, so it is listed for a person.</summary>
    private async Task<BookOutcome> ApplyRefundFailedAsync(IPaymentGateway gateway, GatewayEvent e, CancellationToken ct)
    {
        if (await db.Set<UnreconciledPayment>().AsNoTracking().AnyAsync(u => u.Provider == gateway.Name && u.Reference == e.Reference, ct)) return BookOutcome.AlreadyRecorded;
        logger.LogError("Gateway {Gateway} could not complete refund {Reference} of {Amount} {Currency} on order {OrderId}.", gateway.Name, e.Reference, e.Amount, e.Currency, e.OrderId);
        await RememberAsync(gateway.Name, e, "The provider could not complete this refund, so the buyer has not been paid back. Nothing was recorded on the order.", ct);
        return BookOutcome.Unreconciled;
    }

    private async Task RememberAsync(string provider, GatewayEvent e, string reason, CancellationToken ct)
    {
        db.ChangeTracker.Clear();
        if (await db.Set<UnreconciledPayment>().AsNoTracking().AnyAsync(u => u.Provider == provider && u.Reference == e.Reference, ct))
        {
            // Already listed (the gateway is retrying): keep the reason current, add nothing.
            await db.Set<UnreconciledPayment>().Where(u => u.Provider == provider && u.Reference == e.Reference && u.ResolvedUtc == null)
                .ExecuteUpdateAsync(s => s.SetProperty(u => u.Reason, UnreconciledPaymentService.Truncate(reason, 500)), ct);
            return;
        }
        var listed = new UnreconciledPayment
        {
            Provider = provider, Kind = e.Kind, OrderId = e.OrderId, Amount = e.Amount, Currency = UnreconciledPaymentService.Truncate(e.Currency ?? "", 3),
            Reference = UnreconciledPaymentService.Truncate(e.Reference, 200), Reason = UnreconciledPaymentService.Truncate(reason, 500), CreatedUtc = DateTimeOffset.UtcNow,
        };
        db.Add(listed);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); return; } // a simultaneous replay listed it first, and that one tells the shop

        await mailer.UnreconciledAsync(listed, ct); // only when newly listed: a retried webhook for the same money does not email again
    }
}
