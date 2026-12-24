namespace PiranhaCommerce.Ecommerce;

public interface IUnpaidOrderExpiry
{
    /// <summary>
    /// Cancels orders still at Placed that are older than <paramref name="olderThan"/> and have had no payment of any kind, putting their stock (and
    /// promo use) back and telling the buyer, exactly as a cancel by staff does. An order paid a moment before is left alone: the check is made inside the
    /// cancel itself, after the order row is held. Returns how many were cancelled. Safe to run at any time and from several hosts at once.
    /// </summary>
    Task<int> ExpireAsync(TimeSpan olderThan, CancellationToken ct = default);
}
