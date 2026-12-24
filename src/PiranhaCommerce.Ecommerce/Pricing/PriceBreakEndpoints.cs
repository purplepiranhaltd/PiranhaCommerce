using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

internal sealed class PriceBreakEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        var g = api.MapGroup("/products/{productId:guid}/price-breaks").WithTags("Quantity breaks").RequirePermission(Permissions.CatalogView);
        g.MapGet("/", async (Guid productId, IPriceBreakService svc, CancellationToken ct) =>
            await svc.ListAsync(productId, ct) is { } rows ? Results.Ok(rows) : Results.NotFound());
        g.MapPut("/", async (Guid productId, PriceBreaksInput input, IPriceBreakService svc, CancellationToken ct) =>
                await svc.SetAsync(productId, input, ct) is { } rows ? Results.Ok(rows) : Results.NotFound())
            .RequirePermission(Permissions.PricesManage);
    }
}
