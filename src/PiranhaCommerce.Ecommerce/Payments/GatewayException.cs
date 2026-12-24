namespace PiranhaCommerce.Ecommerce;

/// <summary>A gateway could not do what was asked (it is down, refused the request, or is not configured). The message is for logs, not shoppers: the host answers with a generic one.</summary>
public sealed class GatewayException(string message, Exception? inner = null) : Exception(message, inner);
