namespace PiranhaCommerce.Core.Validation;

/// <summary>Thrown when the signed-in user is not allowed to do this (for example, acting at a stock location they are not assigned to). Maps to HTTP 403.</summary>
public sealed class PiranhaCommerceForbiddenException(string message) : Exception(message);
