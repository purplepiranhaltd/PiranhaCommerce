namespace PiranhaCommerce.Ecommerce;

public interface IBasketService
{
    Task<BasketDto> CreateAsync(BasketCreateInput input, CancellationToken ct = default);

    Task<BasketDto?> GetAsync(Guid basketId, CancellationToken ct = default);

    /// <summary>The shipping methods this basket can use for a destination country, with what each would cost now (after any free-over rule). Null when the basket does not exist.</summary>
    Task<IReadOnlyList<ShippingOptionDto>?> ShippingOptionsAsync(Guid basketId, string countryCode, string? postalCode = null, CancellationToken ct = default);

    /// <summary>
    /// Puts a promo code on an open basket (null or blank removes it). A code that does not exist, is off, outside its dates or used up
    /// is a validation error with one answer; the minimum spend is judged at quote and checkout, as the basket may still grow.
    /// Null when the basket does not exist; conflict once it has been checked out.
    /// </summary>
    Task<BasketDto?> SetPromotionAsync(Guid basketId, string? code, CancellationToken ct = default);

    /// <summary>
    /// Puts a gift voucher on an open basket, to pay with at checkout (null or blank removes it). Every failure (no such code, off,
    /// expired, empty, wrong currency) is the same validation error. Null when the basket does not exist; conflict once checked out.
    /// </summary>
    Task<BasketDto?> SetVoucherAsync(Guid basketId, string? code, CancellationToken ct = default);

    /// <summary>
    /// The customer's open basket they used most recently, or null when they have none. This is how a shopper finds their basket again on a
    /// new device or after signing out, since a basket is otherwise known only by its id.
    /// </summary>
    Task<BasketDto?> OpenForCustomerAsync(Guid customerId, CancellationToken ct = default);

    /// <summary>True only when the basket exists and belongs to that customer.</summary>
    Task<bool> IsOwnedByAsync(Guid basketId, Guid customerId, CancellationToken ct = default);

    /// <summary>
    /// Gives an open basket that has no owner to a customer (for a shopper who started shopping before signing in). Knowing the
    /// basket id is the proof, as it is for every basket call. Already theirs: true. Owned by someone else, checked out or missing: false.
    /// </summary>
    Task<bool> ClaimAsync(Guid basketId, Guid customerId, CancellationToken ct = default);

    /// <summary>
    /// Sets the quantity of a product (0 removes it). Null when the basket does not exist. Only published products can be added;
    /// a basket that has been checked out is read-only (conflict).
    /// </summary>
    Task<BasketDto?> SetLineAsync(Guid basketId, Guid productId, BasketLineInput input, CancellationToken ct = default);

    /// <summary>What checkout would charge right now for a shipping method and destination country. Null when the basket does not exist.</summary>
    Task<QuoteDto?> QuoteAsync(Guid basketId, QuoteInput input, CancellationToken ct = default);
}
