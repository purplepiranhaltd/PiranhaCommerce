namespace PiranhaCommerce.Ecommerce;

public interface ILowStockAlerter
{
    /// <summary>
    /// Emails the alert address(es) one digest of the on-sale products that are newly at or below <see cref="EcommerceOptions.LowStockAlertLevel"/>.
    /// Returns how many products it told them about (0 when off, when nothing is newly low, or when no email could be sent). Safe to run from several copies of the shop at once.
    /// </summary>
    Task<int> RunOnceAsync(CancellationToken ct = default);
}
