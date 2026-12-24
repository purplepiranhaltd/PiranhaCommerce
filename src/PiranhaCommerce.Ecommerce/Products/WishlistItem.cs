using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>One product (or one variant) on a signed-in customer's wishlist. A customer has one wishlist; a product is on it once.</summary>
public class WishlistItem : Entity
{
    public Guid CustomerId { get; set; }

    /// <summary>The product saved: a simple product or one chosen variant (so a shopper can save "the blue one in medium").</summary>
    public Guid ProductId { get; set; }

    public DateTimeOffset AddedUtc { get; set; }

    /// <summary>The price when it was saved, so the shopper can be shown that it has changed.</summary>
    public decimal PriceWhenAdded { get; set; }
}
