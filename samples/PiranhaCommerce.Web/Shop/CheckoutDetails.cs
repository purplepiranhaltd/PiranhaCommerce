namespace PiranhaCommerce.Web.Shop;

/// <summary>What a guest has told checkout so far: where the order goes. Kept in a protected cookie between the two checkout steps.</summary>
public sealed record CheckoutDetails(string Email, string? Recipient, string Line1, string? Line2, string City, string? Region, string? PostalCode, string CountryCode);
