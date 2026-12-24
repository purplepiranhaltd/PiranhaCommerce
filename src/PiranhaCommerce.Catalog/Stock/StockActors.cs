using System.Security.Claims;

namespace PiranhaCommerce.Catalog;

/// <summary>Who is calling, from the verified token: the user id and their email.</summary>
public static class StockActors
{
    public static StockActor ForStaff(this ClaimsPrincipal user) =>
        new(Guid.TryParse(user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null,
            user.FindFirstValue("email") ?? user.FindFirstValue(ClaimTypes.Email) ?? user.Identity?.Name);
}
