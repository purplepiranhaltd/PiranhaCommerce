namespace PiranhaCommerce.Core.Identity;

public sealed record ApiKeyDto(Guid Id, string Name, string Prefix, IReadOnlyList<string> Roles, DateTimeOffset CreatedUtc, DateTimeOffset? ExpiresUtc,
    DateTimeOffset? LastUsedUtc, DateTimeOffset? RevokedUtc)
{
    public bool IsActive(DateTimeOffset now) => RevokedUtc is null && (ExpiresUtc is null || ExpiresUtc > now);
}
