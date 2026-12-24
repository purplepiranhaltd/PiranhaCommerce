using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Catalog;

internal sealed class BrandApiEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        var brands = api.MapGroup("/brands").WithTags("Brands").RequirePermission(Permissions.CatalogView);

        brands.MapGet("/", async (IBrandService svc, CancellationToken ct) => Results.Ok(await svc.ListAsync(ct)));

        brands.MapGet("/{id:guid}", async (Guid id, IBrandService svc, CancellationToken ct) =>
            await svc.GetAsync(id, ct) is { } b ? Results.Ok(b) : Results.NotFound());

        brands.MapGet("/by-slug/{slug}", async (string slug, IBrandService svc, CancellationToken ct) =>
            await svc.GetBySlugAsync(slug, ct) is { } b ? Results.Ok(b) : Results.NotFound());

        brands.MapPost("/", async (BrandInput input, IBrandService svc, CancellationToken ct) =>
            {
                var created = await svc.CreateAsync(input, ct);
                return Results.Created($"/api/v1/brands/{created.Id}", created);
            })
            .RequirePermission(Permissions.CatalogEdit);

        brands.MapPut("/{id:guid}", async (Guid id, BrandInput input, IBrandService svc, CancellationToken ct) =>
                await svc.UpdateAsync(id, input, ct) is { } b ? Results.Ok(b) : Results.NotFound())
            .RequirePermission(Permissions.CatalogEdit);

        brands.MapDelete("/{id:guid}", async (Guid id, IBrandService svc, CancellationToken ct) =>
                await svc.DeleteAsync(id, ct) ? Results.NoContent() : Results.NotFound())
            .RequirePermission(Permissions.CatalogEdit);

        var productBrand = api.MapGroup("/products/{productId:guid}/brand").WithTags("Product brand").RequirePermission(Permissions.CatalogView);

        productBrand.MapGet("/", async (Guid productId, IBrandService svc, CancellationToken ct) =>
            await svc.GetProductBrandAsync(productId, ct) is { } r ? Results.Ok(r) : Results.NotFound());

        productBrand.MapPut("/", async (Guid productId, ProductBrandInput input, IBrandService svc, CancellationToken ct) =>
                await svc.SetProductBrandAsync(productId, input.BrandId, ct) is { } r ? Results.Ok(r) : Results.NotFound())
            .RequirePermission(Permissions.CatalogEdit);
    }
}
