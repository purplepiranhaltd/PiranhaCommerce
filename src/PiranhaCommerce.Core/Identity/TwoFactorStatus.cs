namespace PiranhaCommerce.Core.Identity;

/// <param name="Required">Two-factor sign-in is compulsory for staff, so it cannot be turned off.</param>
public sealed record TwoFactorStatus(bool Enabled, int RecoveryCodesLeft, bool Required = false);
