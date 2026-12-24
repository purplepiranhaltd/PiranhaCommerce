namespace PiranhaCommerce.Core.Validation;

/// <summary>Thrown when a request is valid but conflicts with current state (e.g. deleting something still in use). Maps to HTTP 409.</summary>
public sealed class PiranhaCommerceConflictException(string message) : Exception(message);
