namespace PiranhaCommerce.Customers;

public sealed record TwoFactorStatusDto(bool Enabled, DateTimeOffset? EnabledUtc, int RecoveryCodesRemaining, bool Compulsory);
