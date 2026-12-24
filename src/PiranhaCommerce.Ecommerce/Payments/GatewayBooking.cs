using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal static class GatewayBooking
{
    /// <summary>Books a confirmed gateway event against its order. Throws conflict or validation when it cannot be booked.</summary>
    public static async Task BookAsync(PiranhaCommerceDbContext db, IPaymentService payments, string provider, string note, string actor, GatewayEvent e, CancellationToken ct)
    {
        var orderCurrency = await db.Set<Order>().AsNoTracking().Where(o => o.Id == e.OrderId).Select(o => o.Currency).FirstOrDefaultAsync(ct);
        if (orderCurrency is null) throw new PiranhaCommerceConflictException("No such order.");
        if (!string.Equals(orderCurrency, e.Currency, StringComparison.OrdinalIgnoreCase))
            throw new PiranhaCommerceConflictException($"Currency {e.Currency} does not match the order's {orderCurrency}.");

        if (e.Kind is GatewayEventKind.DisputeOpened or GatewayEventKind.DisputeWon or GatewayEventKind.RefundFailed)
            throw new PiranhaCommerceConflictException("This is not money to book: deal with it at the provider, then resolve it here.");

        // A lost dispute is not the shop refunding: the buyer is not emailed as if they had been.
        var input = new PaymentInput { Amount = e.Amount, Provider = provider, Reference = e.Reference, Note = note, SuppressBuyerEmail = e.Kind == GatewayEventKind.DisputeLost };
        var saved = e.Kind == GatewayEventKind.PaymentConfirmed
            ? await payments.RecordPaymentAsync(e.OrderId, input, actor, ct)
            : await payments.RecordRefundAsync(e.OrderId, input, actor, ct);
        if (saved is null) throw new PiranhaCommerceConflictException("No such order.");
    }
}
