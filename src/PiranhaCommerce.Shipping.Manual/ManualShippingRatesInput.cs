namespace PiranhaCommerce.Shipping.Manual;

/// <summary>Replaces the whole set of rates of a method. An empty list means the method is not offered anywhere until it has rates.</summary>
public sealed class ManualShippingRatesInput
{
    public List<ManualShippingRateInput> Rates { get; set; } = [];
}
