using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Customers;

/// <summary>
/// A named set of customers (trade, staff, VIP...). Staff put customers in and take them out; other packages use membership to decide who may
/// have something (a promotion limited to a group today). A group carries a percentage off for its members; fixed prices per product live with the product (see Ecommerce group prices).
/// </summary>
[Audited]
public class CustomerGroup : AuditableEntity
{
    public required string Name { get; set; }

    /// <summary>Upper-case form of the name, so the database keeps names unique whatever the letter case.</summary>
    public required string NormalizedName { get; set; }
    public string? Description { get; set; }

    /// <summary>Percentage off every product's regular price for this group's members (0 = none). A fixed price set on a product for the group beats it.</summary>
    public decimal DiscountPercent { get; set; }
}
