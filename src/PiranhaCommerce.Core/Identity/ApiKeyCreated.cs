namespace PiranhaCommerce.Core.Identity;

/// <param name="Secret">The whole key. Shown once, when it is made; it cannot be read again.</param>
public sealed record ApiKeyCreated(ApiKeyDto Key, string Secret);
