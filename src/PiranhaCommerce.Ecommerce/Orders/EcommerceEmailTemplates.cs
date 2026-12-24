namespace PiranhaCommerce.Ecommerce;

/// <summary>The emails the online store sends. The wording is the email sender's: this only names the email and says what data it has.</summary>
public static class EcommerceEmailTemplates
{
    public const string OrderConfirmation = "order.confirmation";
    public const string OrderShipped = "order.shipped";
    public const string OrderCancelled = "order.cancelled";
    public const string OrderRefunded = "order.refunded";
    public const string UnreconciledPaymentAlert = "alert.unreconciled-payment";
    public const string ReturnRequested = "alert.return-requested";
    public const string ReturnAnswered = "return.answered";
    public const string DisputeOpened = "alert.dispute-opened";
    public const string BackInStock = "stock.back-in-stock";
    public const string LowStock = "alert.low-stock";
    public const string ReviewReplied = "review.replied";
}
