namespace PiranhaCommerce.Ecommerce;

public enum DiscountStacking
{
    /// <summary>Applies together with the other combinable discounts, one after another in priority order, each on what is left.</summary>
    Combinable = 0,
    /// <summary>Applies alone: if it is worth more than all the combinable discounts together it wins and they are dropped; otherwise it is.</summary>
    Exclusive = 1,
}
