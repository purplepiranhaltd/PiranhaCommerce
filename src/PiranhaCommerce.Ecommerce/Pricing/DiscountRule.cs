using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A discount the shop sets up once. With no <see cref="Code"/> it applies by itself to any basket that qualifies; with a code the shopper has to enter it.
/// What it applies to is the goods named (products, categories with their sub-categories, or everything). It works on the price the buyer already has
/// (sale, group price, quantity break), takes money off before shipping and tax are worked out, and an order keeps its own copy of what was applied.
/// </summary>
[Audited]
public class DiscountRule : AuditableEntity
{
    public required string Name { get; set; }
    /// <summary>Upper-case; empty for an automatic discount. Fixed once set... changeable, but unique among codes and promo codes.</summary>
    public string? Code { get; set; }
    public DiscountKind Kind { get; set; }
    /// <summary>A percentage (0.01 to 100) for <see cref="DiscountKind.PercentOff"/> and <see cref="DiscountKind.BuyXGetY"/>; an amount for <see cref="DiscountKind.AmountOff"/>; unused for free shipping.</summary>
    public decimal Value { get; set; }
    public int? BuyQuantity { get; set; }
    public int? GetQuantity { get; set; }
    /// <summary>Covers every product. Otherwise the named products and categories.</summary>
    public bool AllProducts { get; set; }
    /// <summary>The qualifying goods must cost at least this (before any discount).</summary>
    public decimal? MinSubtotal { get; set; }
    public DateTimeOffset? StartsUtc { get; set; }
    public DateTimeOffset? EndsUtc { get; set; }
    /// <summary>Lower numbers are applied first.</summary>
    public int Priority { get; set; }
    public DiscountStacking Stacking { get; set; }
    public int? MaxRedemptions { get; set; }
    public int Redeemed { get; set; }
    /// <summary>Most orders one signed-in customer may use it on. A guest cannot use a discount that has a limit per customer, because there is no one to count against.</summary>
    public int? MaxPerCustomer { get; set; }
    /// <summary>When set, only signed-in members of this group get it.</summary>
    public Guid? CustomerGroupId { get; set; }
    public bool Active { get; set; } = true;
}
