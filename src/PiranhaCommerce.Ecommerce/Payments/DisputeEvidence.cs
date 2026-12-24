namespace PiranhaCommerce.Ecommerce;

/// <summary>What the shop tells the bank. Every field is optional; the gateway sends the ones it has a place for.</summary>
public sealed record DisputeEvidence(
    string? ProductDescription, string? CustomerName, string? CustomerEmail, string? ShippingAddress, string? ShippingCarrier,
    string? TrackingNumber, DateOnly? ShippingDate, string? Notes, bool Submit, IReadOnlyList<DisputeEvidenceDocument>? Documents = null);
