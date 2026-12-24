using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Api;
using PiranhaCommerce.Customers;

namespace PiranhaCommerce.Ecommerce;

internal sealed class WishlistStorefrontEndpoints : IStorefrontEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder storefront)
    {
        var g = storefront.MapGroup("/wishlist").WithTags("Storefront wishlist").AddEndpointFilter<ActiveCustomerFilter>();
        g.MapGet("/", async (ClaimsPrincipal user, IWishlistService svc, CancellationToken ct) => Results.Ok(await svc.ListAsync(user.CustomerId()!.Value, ct)));
        g.MapPost("/", async (WishlistAddInput input, ClaimsPrincipal user, IWishlistService svc, CancellationToken ct) =>
            Results.Ok(await svc.AddAsync(user.CustomerId()!.Value, input.ProductId, ct)));
        g.MapDelete("/{productId:guid}", async (Guid productId, ClaimsPrincipal user, IWishlistService svc, CancellationToken ct) =>
            await svc.RemoveAsync(user.CustomerId()!.Value, productId, ct) ? Results.NoContent() : Results.NotFound());
        g.MapDelete("/", async (ClaimsPrincipal user, IWishlistService svc, CancellationToken ct) =>
        {
            await svc.ClearAsync(user.CustomerId()!.Value, ct);
            return Results.NoContent();
        });
    }
}
