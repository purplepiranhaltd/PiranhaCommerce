using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Example.Warranty;

internal sealed class WarrantyEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        var g = api.MapGroup("/example-warranty/products/{productId:guid}").WithTags("Warranty").RequirePermission(Permissions.CatalogView);
        g.MapGet("/", async (Guid productId, IWarrantyService svc, CancellationToken ct) =>
            await svc.GetAsync(productId, ct) is { } w ? Results.Ok(w) : Results.NotFound());
        g.MapPut("/", async (Guid productId, WarrantyInput input, IWarrantyService svc, CancellationToken ct) =>
                await svc.SetAsync(productId, input, ct) is { } w ? Results.Ok(w) : Results.NotFound())
            .RequirePermission(WarrantyPermissions.Edit);
    }
}
