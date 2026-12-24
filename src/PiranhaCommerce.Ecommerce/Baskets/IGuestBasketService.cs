namespace PiranhaCommerce.Ecommerce;

/// <summary>What the guest (not signed in) basket routes need beyond the ordinary basket service.</summary>
public interface IGuestBasketService
{
    /// <summary>True when the basket exists and has no owner: the only baskets the guest routes will touch.</summary>
    Task<bool> IsGuestBasketAsync(Guid basketId, CancellationToken ct = default);

    /// <summary>
    /// Moves the lines of a guest basket into a customer's own open basket, adding quantities, and deletes the guest basket. A code or voucher on
    /// it comes along when the target has none. Null when either basket is missing, the target is not the customer's, or the source is not an
    /// open guest basket (all the same answer).
    /// </summary>
    Task<BasketDto?> MergeAsync(Guid basketId, Guid fromBasketId, Guid customerId, CancellationToken ct = default);
}
