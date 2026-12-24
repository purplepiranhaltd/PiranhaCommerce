using PiranhaCommerce.Api.Auth;

namespace PiranhaCommerce.Customers;

/// <summary>Two-factor was just set up as part of signing in: the recovery codes (shown once) and the shopper's token.</summary>
public sealed record SignedInWithRecoveryCodesDto(IReadOnlyList<string> RecoveryCodes, TokenResponse Token);
