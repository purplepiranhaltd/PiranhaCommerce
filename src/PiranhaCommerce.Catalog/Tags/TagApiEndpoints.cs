using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Catalog;

internal sealed class TagApiEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        var tags = api.MapGroup("/tags").WithTags("Tags").RequirePermission(Permissions.CatalogView);

        tags.MapGet("/", async (ITagService svc, CancellationToken ct) => Results.Ok(await svc.ListAsync(ct)));

        tags.MapGet("/{id:guid}", async (Guid id, ITagService svc, CancellationToken ct) =>
            await svc.GetAsync(id, ct) is { } t ? Results.Ok(t) : Results.NotFound());

        tags.MapGet("/by-slug/{slug}", async (string slug, ITagService svc, CancellationToken ct) =>
            await svc.GetBySlugAsync(slug, ct) is { } t ? Results.Ok(t) : Results.NotFound());

        tags.MapPost("/", async (TagInput input, ITagService svc, CancellationToken ct) =>
            {
                var created = await svc.CreateAsync(input, ct);
                return Results.Created($"/api/v1/tags/{created.Id}", created);
            })
            .RequirePermission(Permissions.CatalogEdit);

        tags.MapPut("/{id:guid}", async (Guid id, TagInput input, ITagService svc, CancellationToken ct) =>
                await svc.UpdateAsync(id, input, ct) is { } t ? Results.Ok(t) : Results.NotFound())
            .RequirePermission(Permissions.CatalogEdit);

        tags.MapDelete("/{id:guid}", async (Guid id, ITagService svc, CancellationToken ct) =>
                await svc.DeleteAsync(id, ct) ? Results.NoContent() : Results.NotFound())
            .RequirePermission(Permissions.CatalogEdit);

        var product = api.MapGroup("/products/{productId:guid}/tags").WithTags("Product tags").RequirePermission(Permissions.CatalogView);

        product.MapGet("/", async (Guid productId, ITagService svc, CancellationToken ct) =>
            await svc.GetProductAsync(productId, ct) is { } r ? Results.Ok(r) : Results.NotFound());

        product.MapPut("/", async (Guid productId, ProductTagsInput input, ITagService svc, CancellationToken ct) =>
                await svc.SetProductAsync(productId, input.Tags, ct) is { } r ? Results.Ok(r) : Results.NotFound())
            .RequirePermission(Permissions.CatalogEdit);
    }
}
