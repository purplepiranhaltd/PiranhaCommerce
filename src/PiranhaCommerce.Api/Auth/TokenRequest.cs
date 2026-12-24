namespace PiranhaCommerce.Api.Auth;

/// <param name="Code">The authenticator-app code (or a recovery code) when the person has two-factor sign-in on.</param>
public sealed record TokenRequest(string Email, string Password, string? Code = null);
