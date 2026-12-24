namespace PiranhaCommerce.Customers.SocialSignIn;

public sealed record LinkedIdentityDto(string Provider, string? Email, DateTimeOffset LinkedUtc, DateTimeOffset? LastUsedUtc);
