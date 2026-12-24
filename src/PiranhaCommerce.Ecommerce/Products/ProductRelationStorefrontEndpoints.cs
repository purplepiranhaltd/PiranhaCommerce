using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Api;
using PiranhaCommerce.Customers;

namespace PiranhaCommerce.Ecommerce;

internal sealed class ProductRelationStorefrontEndpoints : IStorefrontEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder storefront)
    {
        storefront.MapGet("/products/{productId:guid}/suggestions", async (Guid productId, System.Security.Claims.ClaimsPrincipal user, IProductRelationService svc, CancellationToken ct) =>
            await svc.ForProductAsync(productId, user.CustomerId(), ct) is { } r ? Results.Ok(r) : Results.NotFound()).AllowAnonymous().WithTags("Storefront suggestions");

        // For a basket: the product ids come from the caller (the shop front knows what is in the basket), so this works for guest baskets and signed-in ones alike.
        storefront.MapGet("/cross-sell", async (Guid[]? productIds, System.Security.Claims.ClaimsPrincipal user, IProductRelationService svc, CancellationToken ct) =>
            Results.Ok(await svc.CrossSellForBasketAsync((productIds ?? []).Take(100).ToList(), user.CustomerId(), ct))).AllowAnonymous().WithTags("Storefront suggestions");
    }
}
