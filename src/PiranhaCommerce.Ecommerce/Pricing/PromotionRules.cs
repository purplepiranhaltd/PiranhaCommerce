using Microsoft.EntityFrameworkCore;

namespace PiranhaCommerce.Ecommerce;

/// <summary>The rules for whether a code works and what it takes off. Used by the basket, the quote and checkout.</summary>
public static class PromotionRules
{
    public const string NotValid = "That code is not valid.";

    public static string Normalize(string code) => code.Trim().ToUpperInvariant();

    /// <summary>Why the code cannot be used right now, or null when it can. <paramref name="goods"/> is the basket's goods total before the discount.</summary>
    public static string? Problem(Promotion? p, decimal goods, DateTimeOffset now, bool eligible = true)
    {
        if (p is null || !p.Active) return NotValid;
        if (!eligible) return NotValid; // a code for a group looks like any other bad code to someone outside it
        if (p.StartsUtc is { } start && start > now) return NotValid;
        if (p.EndsUtc is { } end && end <= now) return NotValid;
        if (p.MaxRedemptions is { } max && p.Redeemed >= max) return "That code has been used up.";
        if (p.MinSubtotal is { } min && goods < min) return $"Spend at least {min:0.##} to use that code.";
        return null;
    }

    /// <summary>What the code takes off the goods: a percentage (rounded to the penny) or a fixed amount, never more than the goods cost.</summary>
    public static decimal Discount(Promotion p, decimal goods)
    {
        var raw = p.Kind == PromotionKind.Percent
            ? Math.Round(goods * Math.Min(p.Value, 100m) / 100m, 2, MidpointRounding.AwayFromZero)
            : p.Value;
        return Math.Max(0m, Math.Min(raw, goods));
    }

    /// <summary>
    /// Shares the discount across the lines in proportion to what each costs, to the penny, so the shares add up to the discount
    /// exactly and no line goes below zero. Used so tax is charged on what each line actually costs after the discount.
    /// </summary>
    public static decimal[] Allocate(IReadOnlyList<decimal> lineTotals, decimal discount)
    {
        var shares = new decimal[lineTotals.Count];
        var goods = lineTotals.Sum();
        discount = Math.Min(discount, goods);
        if (discount <= 0 || goods <= 0) return shares;

        for (var i = 0; i < shares.Length; i++)
            shares[i] = Math.Round(discount * lineTotals[i] / goods, 2, MidpointRounding.AwayFromZero);

        var remainder = discount - shares.Sum();
        foreach (var i in Enumerable.Range(0, shares.Length).OrderByDescending(i => lineTotals[i]).ThenBy(i => i))
        {
            if (remainder == 0) break;
            var take = Math.Clamp(remainder, -shares[i], lineTotals[i] - shares[i]);
            shares[i] += take;
            remainder -= take;
        }
        return shares;
    }
}
