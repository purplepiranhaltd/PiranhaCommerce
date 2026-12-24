using PiranhaCommerce.Core.Email;

namespace PiranhaCommerce.Ecommerce;

internal sealed class EcommerceEmailContributor : IEmailTemplateContributor
{
    public IEnumerable<EmailTemplateDescriptor> GetTemplates() =>
    [
        new(EcommerceEmailTemplates.OrderConfirmation, "Order confirmation", "Sent to the customer when an order is placed.",
        [
            new("reference", "The order reference, e.g. ORD-1001.", "ORD-1001"),
            new("email", "The customer's email address.", "ada@example.com"),
            new("currency", "The currency code, e.g. GBP.", "GBP"),
            new("subtotal", "Goods total before any discount, formatted.", "30.00"),
            new("discount", "What a promo code took off, formatted. Empty when there was none.", "3.00"),
            new("promotionCode", "The promo code used. Empty when there was none.", "SPRING"),
            new("shipping", "The postage charge, formatted.", "5.00"),
            new("shippingMethod", "The name of the postage method. May be empty.", "Royal Mail Tracked"),
            new("tax", "Total tax, formatted.", "3.70"),
            new("total", "The order total, formatted.", "35.70"),
            new("paid", "How much has been paid, formatted. Empty when nothing has.", "35.70"),
            new("stillToPay", "How much is still owed, formatted.", "0.00"),
            new("lines", "The items ordered: a list where each has name, sku, quantity and total.", new List<object?>
            {
                new Dictionary<string, object?> { ["name"] = "Blue mug", ["sku"] = "MUG-BLU", ["quantity"] = 1, ["total"] = "10.00" },
                new Dictionary<string, object?> { ["name"] = "Teapot", ["sku"] = "POT-1", ["quantity"] = 2, ["total"] = "20.00" },
            }),
            new("taxes", "Tax by rate: a list where each has name, rate and amount. Empty when no tax was charged.", new List<object?>
            {
                new Dictionary<string, object?> { ["name"] = "VAT", ["rate"] = "20", ["amount"] = "3.70" },
            }),
            new("shippingAddress", "The delivery address as a list of lines. Empty when there is none.", new List<object?> { "Ada Lovelace", "1 High St", "Leeds", "LS1 1AA", "GB" }),
        ]),

        new(EcommerceEmailTemplates.OrderShipped, "Order sent", "Sent to the customer each time a parcel is recorded as sent.",
        [
            new("reference", "The order reference, e.g. ORD-1001.", "ORD-1001"),
            new("email", "The customer's email address.", "ada@example.com"),
            new("carrier", "The carrier. Empty when none was entered.", "Royal Mail"),
            new("trackingNumber", "The tracking number. Empty when none was entered.", "RM123456789GB"),
            new("trackingUrl", "A web link to track the parcel. Empty when none was entered.", "https://track.example/RM123456789GB"),
            new("lines", "What is in this parcel: a list where each has name, sku and quantity.", new List<object?>
            {
                new Dictionary<string, object?> { ["name"] = "Blue mug", ["sku"] = "MUG-BLU", ["quantity"] = 1 },
            }),
            new("complete", "True when this parcel completes the order, false when more is still to come.", false),
            new("stillToSend", "What has not been sent yet: a list where each has name, sku and quantity. Empty when the order is complete.", new List<object?>
            {
                new Dictionary<string, object?> { ["name"] = "Teapot", ["sku"] = "POT-1", ["quantity"] = 2 },
            }),
            new("shippingAddress", "The delivery address as a list of lines. Empty when there is none.", new List<object?> { "Ada Lovelace", "1 High St", "Leeds", "LS1 1AA", "GB" }),
        ]),

        new(EcommerceEmailTemplates.OrderCancelled, "Order cancelled", "Sent to the customer when an order is cancelled.",
        [
            new("reference", "The order reference, e.g. ORD-1001.", "ORD-1001"),
            new("email", "The customer's email address.", "ada@example.com"),
            new("currency", "The currency code, e.g. GBP.", "GBP"),
            new("total", "The order total, formatted.", "35.70"),
            new("stillToRefund", "Money the customer paid that has not been given back yet, formatted. Empty when nothing is owed to them.", "35.70"),
        ]),

        new(EcommerceEmailTemplates.OrderRefunded, "Refund made", "Sent to the customer when a refund is recorded on their order.",
        [
            new("reference", "The order reference, e.g. ORD-1001.", "ORD-1001"),
            new("email", "The customer's email address.", "ada@example.com"),
            new("currency", "The currency code, e.g. GBP.", "GBP"),
            new("amount", "This refund, formatted.", "10.00"),
            new("totalRefunded", "All refunds on the order so far, formatted.", "10.00"),
            new("orderTotal", "The order total, formatted.", "35.70"),
        ]),

        new(EcommerceEmailTemplates.UnreconciledPaymentAlert, "Unreconciled payment (to the shop)", "Sent to the shop's alert address when money a payment provider confirmed could not be booked against an order and needs a person.",
        [
            new("provider", "The payment provider's name, e.g. stripe.", "stripe"),
            new("kind", "What it was: PaymentConfirmed, RefundConfirmed, DisputeLost or RefundFailed.", "PaymentConfirmed"),
            new("amount", "The amount, formatted.", "35.70"),
            new("currency", "The currency code, e.g. GBP.", "GBP"),
            new("providerReference", "The provider's id for the payment or refund.", "pi_3Abc123"),
            new("orderReference", "The order reference when the order exists, e.g. ORD-1001. Empty when the provider named an order that is not here.", "ORD-1001"),
            new("reason", "Why it could not be booked.", "The order is cancelled."),
        ]),
        new(EcommerceEmailTemplates.DisputeOpened, "Payment disputed (to the shop)", "Sent to the shop's alert address when a buyer disputes a card payment with their bank. There is a deadline to answer.",
        [
            new("provider", "The payment provider's name, e.g. stripe.", "stripe"),
            new("orderReference", "The order reference, e.g. ORD-1001.", "ORD-1001"),
            new("amount", "The amount disputed, formatted.", "35.70"),
            new("currency", "The currency code, e.g. GBP.", "GBP"),
            new("reason", "The reason the bank gave. May be empty.", "product_not_received"),
            new("respondBy", "The date the shop must answer by, e.g. 2026-12-01. Empty when the provider did not say.", "2026-12-01"),
            new("providerReference", "The provider's id for the dispute.", "dp_1Abc"),
        ]),

        new(EcommerceEmailTemplates.BackInStock, "Back in stock", "Sent to a shopper who asked to be told when a sold-out product can be bought again. Sent once per request.",
        [
            new("email", "The address the request was made with.", "ada@example.com"),
            new("productName", "The product's name.", "Blue mug"),
            new("sku", "The product's SKU. May be empty.", "MUG-BLU"),
            new("productId", "The product's id, for building a link to it.", "6f1c0a3e-2a8d-4a43-9a53-0d1f8d5a9b11"),
            new("unsubscribeToken", "The secret that removes this request (DELETE /storefront/stock-alerts/{token}).", "9f2c4b7a1d3e5f60"),
            new("unsubscribeUrl", "A ready-made unsubscribe link, when PiranhaCommerce:Ecommerce:StockAlertUnsubscribeUrlTemplate is set. Otherwise empty.", "https://shop.example/stock-alerts/unsubscribe?token=9f2c4b7a1d3e5f60"),
        ]),

        new(EcommerceEmailTemplates.LowStock, "Low stock (to the shop)", "Sent to the shop's alert address when products on sale fall to the low stock level (PiranhaCommerce:Ecommerce:LowStockAlertLevel). One email lists everything that has newly run low.",
        [
            new("level", "The level the shop chose: products at or below this are listed.", "5"),
            new("count", "How many products are listed.", 2),
            new("products", "The products: a list where each has name, sku, quantity (on hand across every location) and productId.", new List<object?>
            {
                new Dictionary<string, object?> { ["name"] = "Blue mug", ["sku"] = "MUG-BLU", ["quantity"] = "2", ["productId"] = "6f1c0a3e-2a8d-4a43-9a53-0d1f8d5a9b11" },
                new Dictionary<string, object?> { ["name"] = "Teapot", ["sku"] = "POT-1", ["quantity"] = "0", ["productId"] = "0b8e5c2d-91f4-4a36-8d0b-5f2e7a4c1d63" },
            }),
        ]),

        new(EcommerceEmailTemplates.ReturnRequested, "Return requested (to the shop)", "Sent to the shop's alert address when a buyer asks to send goods back.",
        [
            new("orderReference", "The order reference, e.g. ORD-1001.", "ORD-1001"),
            new("reason", "The reason the buyer gave.", "Too small"),
            new("lines", "The items: a list where each has name, sku and quantity.", new List<object?>
            {
                new Dictionary<string, object?> { ["name"] = "Blue mug", ["sku"] = "MUG-BLU", ["quantity"] = 1 },
            }),
        ]),

        new(EcommerceEmailTemplates.ReviewReplied, "Shop replied to your review", "Sent to a shopper the first time the shop replies to their product review. Not sent again when the reply is changed.",
        [
            new("email", "The reviewer's email address.", "ada@example.com"),
            new("displayName", "The name shown with the review.", "Ada L."),
            new("productName", "The product's name.", "Blue mug"),
            new("productSlug", "The product's slug, for building a link to it. May be empty.", "blue-mug"),
            new("productId", "The product's id.", "6f1c0a3e-2a8d-4a43-9a53-0d1f8d5a9b11"),
            new("rating", "The stars they gave, 1 to 5.", 4),
            new("reviewTitle", "The review's title. May be empty.", "Lovely colour"),
            new("reply", "The shop's reply, as plain text.", "Thank you, we are so glad you like it."),
            new("published", "True when the review is approved and shoppers can see the reply. False while it still waits for approval.", true),
        ]),

        new(EcommerceEmailTemplates.ReturnAnswered, "Return request answered", "Sent to the buyer when staff approve or turn down their request to send goods back.",
        [
            new("reference", "The order reference, e.g. ORD-1001.", "ORD-1001"),
            new("email", "The customer's email address.", "ada@example.com"),
            new("approved", "True when the request was approved, false when it was turned down.", true),
            new("note", "What the shop wrote to the buyer. Empty when nothing was added.", "Please send it to the address on the label."),
            new("lines", "The items asked about: a list where each has name, sku and quantity.", new List<object?>
            {
                new Dictionary<string, object?> { ["name"] = "Blue mug", ["sku"] = "MUG-BLU", ["quantity"] = 1 },
            }),
        ]),
    ];
}
