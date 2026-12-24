using System.Security.Claims;

namespace PiranhaCommerce.Customers;

/// <summary>Who is calling the storefront API. The id comes only from the verified token, never from the request body or URL.</summary>
public static class StorefrontUser
{
    /// <summary>The signed-in customer's id from the token, or null.</summary>
    public static Guid? CustomerId(this ClaimsPrincipal user)
        => Guid.TryParse(user.FindFirstValue("sub"), out var id) ? id : null;

    /// <summary>The session version the token was issued with. A token from before versions existed has none, which counts as 0.</summary>
    public static Guid? SessionId(this ClaimsPrincipal user)
        => Guid.TryParse(user.FindFirstValue("sid"), out var id) ? id : null;

    public static int SessionVersion(this ClaimsPrincipal user)
        => int.TryParse(user.FindFirstValue("sv"), out var v) ? v : 0;
}
