using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class DisputeEvidenceInput
{
    [StringLength(5000)] public string? ProductDescription { get; set; }
    [StringLength(200)] public string? CustomerName { get; set; }
    [EmailAddress, StringLength(256)] public string? CustomerEmail { get; set; }
    [StringLength(500)] public string? ShippingAddress { get; set; }
    [StringLength(100)] public string? ShippingCarrier { get; set; }
    [StringLength(100)] public string? TrackingNumber { get; set; }
    public DateOnly? ShippingDate { get; set; }
    /// <summary>Anything else that shows the buyer received what they paid for.</summary>
    [StringLength(10000)] public string? Notes { get; set; }
    /// <summary>False saves it at the provider and can be changed; true sends it to the bank and is final.</summary>
    public bool Submit { get; set; }
}
