namespace PiranhaCommerce.Ecommerce;

public interface IWishlistService
{
    /// <summary>The customer's wishlist, newest first.</summary>
    Task<IReadOnlyList<WishlistItemDto>> ListAsync(Guid customerId, CancellationToken ct = default);

    /// <summary>
    /// Saves a product. Saving one already saved is a quiet success. Validation error when the product is not on sale;
    /// conflict when the wishlist is full.
    /// </summary>
    Task<WishlistItemDto> AddAsync(Guid customerId, Guid productId, CancellationToken ct = default);

    Task<bool> RemoveAsync(Guid customerId, Guid productId, CancellationToken ct = default);
    Task<int> ClearAsync(Guid customerId, CancellationToken ct = default);

    /// <summary>The products on the most wishlists, most first.</summary>
    Task<IReadOnlyList<WishlistDemandDto>> DemandAsync(CancellationToken ct = default);
}
