namespace PiranhaCommerce.Ecommerce;

public static class OrderStages
{
    /// <summary>The only moves allowed. Completed and Cancelled are final.</summary>
    public static IReadOnlyList<OrderStage> Next(OrderStage from) => from switch
    {
        OrderStage.Placed => [OrderStage.Processing, OrderStage.Cancelled],
        OrderStage.Processing => [OrderStage.Completed, OrderStage.Cancelled],
        _ => [],
    };
}
