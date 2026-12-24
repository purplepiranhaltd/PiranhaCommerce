namespace PiranhaCommerce.Customers;

/// <param name="Code">The authenticator-app code (or a recovery code), when the shopper has two-factor sign-in on.</param>
public sealed record SignInInput(string Email, string Password, string? Code = null);
