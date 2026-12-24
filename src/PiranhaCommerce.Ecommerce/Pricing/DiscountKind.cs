namespace PiranhaCommerce.Ecommerce;

public enum DiscountKind
{
    /// <summary>A percentage off the qualifying goods.</summary>
    PercentOff = 0,
    /// <summary>A fixed amount off the qualifying goods, never more than they cost.</summary>
    AmountOff = 1,
    /// <summary>Buy <see cref="DiscountRule.BuyQuantity"/>, get <see cref="DiscountRule.GetQuantity"/> of the qualifying goods at <see cref="DiscountRule.Value"/> percent off (100 is free). The cheapest units are the ones discounted.</summary>
    BuyXGetY = 2,
    /// <summary>Delivery is free.</summary>
    FreeShipping = 3,
}
