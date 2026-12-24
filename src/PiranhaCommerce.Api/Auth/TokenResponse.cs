namespace PiranhaCommerce.Api.Auth;

/// <param name="RefreshToken">Shoppers only, and only when refresh tokens are switched on: swap it at the refresh endpoint for the next access token. Shown once.</param>
public sealed record TokenResponse(string AccessToken, string TokenType, int ExpiresIn, string? RefreshToken = null);
