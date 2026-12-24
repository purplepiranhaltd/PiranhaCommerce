using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Core.Email;

namespace PiranhaCommerce.Ecommerce;

internal static class OrderEmails
{
    public static EmailMessage Confirmation(OrderDto o)
    {
        var inv = CultureInfo.InvariantCulture;
        string Money(decimal v) => v.ToString("N2", inv);
        var variables = new Dictionary<string, object?>
        {
            ["reference"] = o.Reference, ["email"] = o.Email, ["currency"] = o.Currency,
            ["subtotal"] = Money(o.Subtotal), ["discount"] = o.DiscountTotal > 0 ? Money(o.DiscountTotal) : null, ["promotionCode"] = o.PromotionCode,
            ["shipping"] = Money(o.ShippingTotal), ["shippingMethod"] = o.ShippingMethodName, ["tax"] = Money(o.TaxTotal), ["total"] = Money(o.Total),
            ["paid"] = o.AmountPaid > 0 ? Money(o.AmountPaid) : null, ["stillToPay"] = Money(Math.Max(0m, o.Total - o.AmountPaid + o.AmountRefunded)),
            ["lines"] = o.Lines.Select(l => (object?)new Dictionary<string, object?>
                { ["name"] = l.Name, ["sku"] = l.Sku, ["quantity"] = l.Quantity, ["total"] = Money(l.LineTotal) }).ToList(),
            ["taxes"] = (o.Taxes ?? []).Where(t => t.Amount > 0).Select(t => (object?)new Dictionary<string, object?>
                { ["name"] = t.Name, ["rate"] = t.Rate.ToString("0.####", inv), ["amount"] = Money(t.Amount) }).ToList(),
            ["shippingAddress"] = o.ShippingAddress is { } a
                ? new[] { a.Recipient, a.Line1, a.Line2, a.City, a.Region, a.PostalCode, a.CountryCode }.Where(l => !string.IsNullOrWhiteSpace(l)).Cast<object?>().ToList()
                : new List<object?>(),
        };
        return new EmailMessage(o.Email, EcommerceEmailTemplates.OrderConfirmation, variables);
    }

    private static string Money(decimal v) => v.ToString("N2", CultureInfo.InvariantCulture);

    private static List<object?> Address(OrderAddress? a) => a is null
        ? []
        : new[] { a.Recipient, a.Line1, a.Line2, a.City, a.Region, a.PostalCode, a.CountryCode }.Where(l => !string.IsNullOrWhiteSpace(l)).Cast<object?>().ToList();

    private static List<object?> Items(IEnumerable<(string Name, string? Sku, int Quantity)> items) =>
        items.Select(i => (object?)new Dictionary<string, object?> { ["name"] = i.Name, ["sku"] = i.Sku, ["quantity"] = i.Quantity }).ToList();

    /// <summary>The order is read AFTER the parcel is saved, so what is "still to send" already excludes it.</summary>
    public static EmailMessage Shipped(Order o, ShipmentDto parcel)
    {
        var unsent = o.Lines.OrderBy(l => l.Position).Where(l => l.Quantity > l.QuantityShipped).Select(l => (l.Name, l.Sku, l.Quantity - l.QuantityShipped)).ToList();
        return new EmailMessage(o.Email, EcommerceEmailTemplates.OrderShipped, new Dictionary<string, object?>
        {
            ["reference"] = OrderNumbers.Format(o.Number), ["email"] = o.Email,
            ["carrier"] = parcel.Carrier, ["trackingNumber"] = parcel.TrackingNumber, ["trackingUrl"] = parcel.TrackingUrl,
            ["lines"] = Items(parcel.Lines.Select(l => (l.Name, l.Sku, l.Quantity))),
            ["complete"] = unsent.Count == 0,
            ["stillToSend"] = Items(unsent),
            ["shippingAddress"] = Address(o.ShippingAddress),
        });
    }

    public static EmailMessage Cancelled(string email, long number, string currency, decimal total, decimal paid, decimal refunded)
    {
        var owed = Math.Max(0m, paid - refunded);
        return new EmailMessage(email, EcommerceEmailTemplates.OrderCancelled, new Dictionary<string, object?>
        {
            ["reference"] = OrderNumbers.Format(number), ["email"] = email, ["currency"] = currency, ["total"] = Money(total),
            ["stillToRefund"] = owed > 0 ? Money(owed) : null,
        });
    }

    public static EmailMessage Refunded(string email, long number, string currency, decimal amount, decimal totalRefunded, decimal orderTotal) =>
        new(email, EcommerceEmailTemplates.OrderRefunded, new Dictionary<string, object?>
        {
            ["reference"] = OrderNumbers.Format(number), ["email"] = email, ["currency"] = currency, ["amount"] = Money(amount),
            ["totalRefunded"] = Money(totalRefunded), ["orderTotal"] = Money(orderTotal),
        });
}
