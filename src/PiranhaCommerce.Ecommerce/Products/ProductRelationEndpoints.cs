using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

internal sealed class ProductRelationEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        var g = api.MapGroup("/products/{productId:guid}/relations").WithTags("Related products").RequirePermission(Permissions.CatalogView);
        g.MapGet("/", async (Guid productId, IProductRelationService svc, CancellationToken ct) =>
            await svc.GetAsync(productId, ct) is { } r ? Results.Ok(r) : Results.NotFound());
        g.MapPut("/", async (Guid productId, ProductRelationsInput input, IProductRelationService svc, CancellationToken ct) =>
            await svc.SetAsync(productId, input, ct) is { } r ? Results.Ok(r) : Results.NotFound()).RequirePermission(Permissions.CatalogEdit);
    }
}
