namespace PiranhaCommerce.Web.Shop;

/// <summary>A signed-in shopper, as the cookie says.</summary>
public sealed record Shopper(Guid Id, string Email, string? Name);
