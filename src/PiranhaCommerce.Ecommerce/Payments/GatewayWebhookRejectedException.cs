namespace PiranhaCommerce.Ecommerce;

public sealed class GatewayWebhookRejectedException(string message) : Exception(message);
