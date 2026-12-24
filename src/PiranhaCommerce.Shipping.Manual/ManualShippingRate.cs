using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Shipping.Manual;

/// <summary>
/// One row of a manual method's price table. A row covers a destination (a country, <c>*</c> for every other country, or a shipping zone),
/// a weight band and a basket-value band. Its price is <see cref="Price"/> + <see cref="PercentOfGoods"/>% of the goods + <see cref="PerKg"/>
/// for every kilogram over the band's starting weight.
/// </summary>
[Audited]
public class ManualShippingRate : Entity
{
    public Guid ShippingMethodId { get; set; }

    /// <summary>The destination country (or <c>*</c>), for a rate set by country. Empty for a rate set by zone.</summary>
    public string? CountryCode { get; set; }

    /// <summary>The zone, for a rate set by zone. A method uses one kind or the other, never both.</summary>
    public Guid? ZoneId { get; set; }

    /// <summary>From this weight (inclusive) ...</summary>
    public int MinWeightGrams { get; set; }
    /// <summary>... up to this one (exclusive); null for no limit.</summary>
    public int? MaxWeightGrams { get; set; }

    /// <summary>From this basket value (goods after discounts, inclusive) ...</summary>
    public decimal MinGoodsValue { get; set; }
    /// <summary>... up to this one (exclusive); null for no limit.</summary>
    public decimal? MaxGoodsValue { get; set; }

    /// <summary>The fixed part of the price.</summary>
    public decimal Price { get; set; }
    /// <summary>Added: this percentage of the goods (for example 5 for 5%).</summary>
    public decimal PercentOfGoods { get; set; }
    /// <summary>Added: this much for each kilogram over <see cref="MinWeightGrams"/> (part kilograms count in proportion).</summary>
    public decimal PerKg { get; set; }
}
