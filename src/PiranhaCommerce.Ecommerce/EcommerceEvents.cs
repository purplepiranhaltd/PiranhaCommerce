namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// The events the shop publishes (sent as webhooks when that package is installed). Each carries ids, the order reference, states and money, never
/// names, emails or addresses: a receiver fetches what it needs from the API.
/// </summary>
public static class EcommerceEvents
{
    public const string OrderPlaced = "order.placed";
    public const string OrderStageChanged = "order.stage_changed";
    public const string PaymentReceived = "payment.received";
    public const string PaymentRefunded = "payment.refunded";
    public const string ShipmentCreated = "shipment.created";
    public const string ReturnCreated = "return.created";
    public const string DisputeOpened = "dispute.opened";
    public const string DisputeClosed = "dispute.closed";

    internal static object Order(Guid orderId, long number) => new { orderId, number, reference = OrderNumbers.Format(number) };
}
