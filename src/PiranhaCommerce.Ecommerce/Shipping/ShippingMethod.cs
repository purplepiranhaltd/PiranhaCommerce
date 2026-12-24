using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A way of getting an order to the buyer. What it costs is worked out by its <see cref="Provider"/> (see <see cref="IShippingRateProvider"/>);
/// the shop then applies <see cref="FreeOver"/> and any free-shipping discount.
/// </summary>
[Audited]
public class ShippingMethod : AuditableEntity
{
    public required string Name { get; set; }
    /// <summary>The <see cref="IShippingRateProvider.Key"/> that prices this method.</summary>
    public string Provider { get; set; } = "manual";
    /// <summary>Shipping is free when the basket subtotal reaches this amount.</summary>
    public decimal? FreeOver { get; set; }
    public bool Active { get; set; } = true;
    public int Position { get; set; }

    // The shop's own rules for when the method is offered, checked before the provider is asked (see ShippingRules). Empty: no limit.
    // Destinations and goods it cannot carry are kept in ShippingMethodCountry, ShippingMethodZone and the two exclusion tables.

    /// <summary>Offered only when the parcel weighs at least this much.</summary>
    public int? MinWeightGrams { get; set; }
    /// <summary>Offered only when the parcel weighs no more than this.</summary>
    public int? MaxWeightGrams { get; set; }
    /// <summary>Offered only when the goods after discounts cost at least this.</summary>
    public decimal? MinGoodsValue { get; set; }
    /// <summary>Offered only when the goods after discounts cost no more than this.</summary>
    public decimal? MaxGoodsValue { get; set; }
    /// <summary>Offered only to signed-in members of this group.</summary>
    public Guid? CustomerGroupId { get; set; }
    /// <summary>Methods with the same group name are shown as one choice: only the cheapest of them is in the shipping options.</summary>
    public string? OptionGroup { get; set; }
}
