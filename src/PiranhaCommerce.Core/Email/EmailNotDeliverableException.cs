namespace PiranhaCommerce.Core.Email;

/// <summary>
/// A sender throws this when trying again cannot help: it is not set up, has no template for the key, or the address is not one it can send to.
/// A queue gives up on the email at once instead of retrying it.
/// </summary>
public sealed class EmailNotDeliverableException(string message) : Exception(message);
