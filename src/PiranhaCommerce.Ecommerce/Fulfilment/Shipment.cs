using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// One parcel sent to the buyer: which lines (and how many of each) left, when, and how to track it. Shipments are a record, never
/// edited. They do not touch stock: the stock was taken from the shelf when the order was placed.
/// </summary>
public class Shipment : Entity
{
    public Guid OrderId { get; set; }
    /// <summary>Where it was sent from. Empty for parcels recorded before this was kept. Never shown to the buyer.</summary>
    public Guid? LocationId { get; set; }
    public DateTimeOffset ShippedUtc { get; set; }
    public string? Carrier { get; set; }
    public string? TrackingNumber { get; set; }
    /// <summary>An http(s) address the buyer can follow. Checked on the way in, because it is shown to the buyer as a link.</summary>
    public string? TrackingUrl { get; set; }
    public string? Actor { get; set; }
    public List<ShipmentLine> Lines { get; set; } = [];
}
