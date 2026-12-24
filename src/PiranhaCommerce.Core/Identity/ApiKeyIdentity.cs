namespace PiranhaCommerce.Core.Identity;

/// <summary>Who an accepted key acts as.</summary>
public sealed record ApiKeyIdentity(Guid UserId, string Email, string Name, IReadOnlyList<string> Roles);
