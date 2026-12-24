using Microsoft.EntityFrameworkCore;

namespace PiranhaCommerce.Ecommerce;

/// <param name="LineDiscounts">Each line's discount, in the order the lines were given.</param>
/// <param name="CodeProblem">Why the code the buyer entered gave nothing (when it was one of these discounts' codes), else null.</param>
/// <param name="CodeIsDiscount">True when the code the buyer entered is one of these discounts' codes (so it is not a promo code).</param>
internal sealed record DiscountPlan(IReadOnlyList<decimal> LineDiscounts, bool FreeShipping, IReadOnlyList<AppliedRule> Applied, string? CodeProblem, bool CodeIsDiscount)
{
    public decimal Total => LineDiscounts.Sum();
    public static DiscountPlan None(int lines) => new(new decimal[lines], false, [], null, false);
}
