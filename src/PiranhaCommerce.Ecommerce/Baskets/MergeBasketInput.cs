namespace PiranhaCommerce.Ecommerce;

public sealed class MergeBasketInput
{
    /// <summary>The guest basket (one with no owner) whose lines are moved into this one.</summary>
    public Guid FromBasketId { get; set; }
}
