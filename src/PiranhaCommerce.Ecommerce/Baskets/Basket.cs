using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// Items a shopper intends to buy. Holds no prices: they are read from the catalogue every time, and copied onto the order at checkout.
/// The id is an unguessable GUID, which is the only thing a storefront needs to keep.
/// </summary>
public class Basket : AuditableEntity
{
    public BasketStatus Status { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? OrderId { get; set; }
    /// <summary>The promo code the shopper entered (upper-case), or null. Checked again, and used up, at checkout.</summary>
    public string? PromotionCode { get; set; }
    /// <summary>The gift voucher the shopper will pay with (a reference, not the code: only a hash of the code is ever stored).</summary>
    public Guid? VoucherId { get; set; }
    public List<BasketLine> Lines { get; set; } = [];
}
