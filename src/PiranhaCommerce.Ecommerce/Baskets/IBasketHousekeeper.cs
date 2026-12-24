namespace PiranhaCommerce.Ecommerce;

public interface IBasketHousekeeper
{
    /// <summary>
    /// Deletes open baskets nobody has touched for <paramref name="olderThan"/> (their lines go with them). Checked-out baskets are never
    /// touched: they are the record of an order. Returns how many were deleted. Safe to run at any time and from several hosts at once.
    /// </summary>
    Task<int> RemoveAbandonedAsync(TimeSpan olderThan, CancellationToken ct = default);
}
