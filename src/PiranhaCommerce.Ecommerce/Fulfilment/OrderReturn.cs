using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// Goods that came back from the buyer, recorded when they arrive. Putting them back on the shelf is a choice per line (a damaged
/// item is written off, not restocked). Money is separate: <see cref="SuggestedRefund"/> is only a suggestion; the refund is its own
/// payment record, made by staff or sent through the payment provider.
/// </summary>
public class OrderReturn : Entity
{
    public Guid OrderId { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public required string Reason { get; set; }
    public string? Note { get; set; }
    public string? Actor { get; set; }
    /// <summary>Where restocked goods went back. Recorded so that locations can matter later.</summary>
    public Guid LocationId { get; set; }
    public decimal SuggestedRefund { get; set; }
    /// <summary>True when this return also covers the delivery charge (and its tax). Only one return per order may.</summary>
    public bool ShippingIncluded { get; set; }
    public List<OrderReturnLine> Lines { get; set; } = [];
}
