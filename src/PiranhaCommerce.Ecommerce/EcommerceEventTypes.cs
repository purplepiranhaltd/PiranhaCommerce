using PiranhaCommerce.Core.Events;

namespace PiranhaCommerce.Ecommerce;

internal sealed class EcommerceEventTypes : IEventTypeContributor
{
    public IEnumerable<EventTypeInfo> GetEventTypes() =>
    [
        new(EcommerceEvents.OrderPlaced, "An order was placed at the checkout."),
        new(EcommerceEvents.OrderStageChanged, "An order moved to another stage (processing, completed, cancelled...)."),
        new(EcommerceEvents.PaymentReceived, "A payment was recorded against an order."),
        new(EcommerceEvents.PaymentRefunded, "A refund was recorded against an order."),
        new(EcommerceEvents.ShipmentCreated, "A parcel was recorded as sent."),
        new(EcommerceEvents.ReturnCreated, "A return was recorded."),
        new(EcommerceEvents.DisputeOpened, "A customer disputed a payment."),
        new(EcommerceEvents.DisputeClosed, "A payment dispute was won or lost."),
    ];
}
