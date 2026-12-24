namespace PiranhaCommerce.Ecommerce;

public interface IStockAlertNotifier
{
    /// <summary>Emails everyone waiting for a product that can be bought again. Returns how many were sent. Safe to run from several copies of the shop at once.</summary>
    Task<int> RunOnceAsync(CancellationToken ct = default);
}
