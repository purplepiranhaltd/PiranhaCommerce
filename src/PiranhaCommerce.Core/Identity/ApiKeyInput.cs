namespace PiranhaCommerce.Core.Identity;

public sealed record ApiKeyInput(string Name, IReadOnlyList<string>? Roles, DateTimeOffset? ExpiresUtc = null);
