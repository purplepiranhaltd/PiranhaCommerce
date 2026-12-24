using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

internal sealed class WishlistEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        api.MapGet("/wishlists/demand", async (IWishlistService svc, CancellationToken ct) => Results.Ok(await svc.DemandAsync(ct))).WithTags("Wishlists").RequirePermission(Permissions.CustomersView);
    }
}
