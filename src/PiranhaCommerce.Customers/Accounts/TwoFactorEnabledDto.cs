namespace PiranhaCommerce.Customers;

/// <param name="RecoveryCodes">Shown once. Each works one time in place of an authenticator code.</param>
public sealed record TwoFactorEnabledDto(IReadOnlyList<string> RecoveryCodes);
