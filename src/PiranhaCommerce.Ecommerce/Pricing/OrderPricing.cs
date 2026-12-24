using Microsoft.EntityFrameworkCore;

namespace PiranhaCommerce.Ecommerce;

/// <summary>The one place totals are worked out, used by the quote and by checkout so they can never disagree.</summary>
public static class OrderPricing
{
    /// <param name="price">What the method's provider charges for this parcel.</param>
    public static decimal ShippingFor(ShippingMethod? method, decimal subtotal, decimal? price = null)
        => method is null ? 0m : method.FreeOver is { } free && subtotal >= free ? 0m : price ?? 0m;

    /// <summary>
    /// What the buyer pays for the goods after every discount: the figure shipping is priced on (rates by basket value, "free over").
    /// Worked out exactly as <see cref="Price"/> does, so a provider is asked about the same amount the order then shows.
    /// </summary>
    public static decimal GoodsAfterDiscount(IReadOnlyList<decimal> lineTotals, decimal discount, IReadOnlyList<decimal>? ruleShares = null)
    {
        var first = ruleShares ?? new decimal[lineTotals.Count];
        var promo = PromotionRules.Allocate(lineTotals.Select((l, i) => l - first[i]).ToList(), discount);
        return lineTotals.Sum() - first.Sum() - promo.Sum();
    }

    /// <summary>
    /// The money figures before tax, worked out in one place so the quote and checkout can never disagree: the discount is shared
    /// across the lines, and shipping is priced on the goods AFTER the discount (so "free over 50" means what the shopper actually
    /// pays for goods). The discount never reduces shipping directly.
    /// </summary>
    /// <param name="discount">What the promo code takes off the goods; limited here to the goods total.</param>
    public static PricedSale Price(
        IReadOnlyList<decimal> lineTotals, decimal discount, ShippingMethod? method,
        decimal? shippingPrice = null, IReadOnlyList<decimal>? ruleShares = null, bool freeShipping = false)
    {
        // Discount rules come off first (already shared across the lines); the promo code then takes its share of what is left.
        var first = ruleShares ?? new decimal[lineTotals.Count];
        var promo = PromotionRules.Allocate(lineTotals.Select((l, i) => l - first[i]).ToList(), discount);
        var shares = lineTotals.Select((_, i) => first[i] + promo[i]).ToList();
        var goodsAfterDiscount = lineTotals.Sum() - shares.Sum();
        var shipping = freeShipping ? 0m : ShippingFor(method, goodsAfterDiscount, shippingPrice);
        return new PricedSale(lineTotals.Select((l, i) => l - shares[i]).ToList(), shipping, shares);
    }

    /// <summary>
    /// The totals once the tax provider has answered. Tax is charged per line on its discounted price, and on shipping, each rounded
    /// to the penny on its own (the way an invoice adds up).
    /// </summary>
    public static TaxCalculation Total(PricedSale sale, TaxResult result)
    {
        var tax = result.Lines.Sum(l => l.Amount) + result.Shipping.Amount;
        var breakdown = result.Lines.Append(result.Shipping).Where(t => t.Name is not null)
            .GroupBy(t => (Name: t.Name!, t.Rate))
            .Select(g => new TaxLineDto(g.Key.Name, g.Key.Rate, g.Sum(t => t.Amount)))
            .OrderByDescending(t => t.Rate).ThenBy(t => t.Name).ToList();
        var (name, rate) = breakdown.Count switch { 0 => ((string?)null, 0m), 1 => (breakdown[0].Name, breakdown[0].Rate), _ => ("Tax", 0m) };
        return new TaxCalculation(result.Lines, result.Shipping, tax, sale.LineAmounts.Sum() + sale.Shipping + tax, name, rate, breakdown,
            sale.Shipping, sale.LineDiscounts.Sum(), sale.LineDiscounts);
    }

    /// <summary>A price with tax added at a rate, rounded to the penny (for showing a unit price; charges come from the tax provider).</summary>
    public static decimal IncludingTax(decimal price, decimal ratePercent) => price + Math.Round(price * ratePercent / 100m, 2, MidpointRounding.AwayFromZero);
}
