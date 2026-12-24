namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// Remembers that the shop's alert address has been told a product is low, so the next check does not tell it again. The row goes when the product is
/// no longer low, so the next time it runs short is a new alert. The product id is the key: two copies of the shop cannot both add it.
/// </summary>
public class LowStockAlertState
{
    public Guid ProductId { get; set; }
    public DateTimeOffset AlertedUtc { get; set; }
}
