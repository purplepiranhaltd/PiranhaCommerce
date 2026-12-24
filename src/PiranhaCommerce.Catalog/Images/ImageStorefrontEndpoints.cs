using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PiranhaCommerce.Api;

namespace PiranhaCommerce.Catalog;

/// <summary>
/// Pictures for shop fronts and browsers: anonymous and cacheable. An image is found by its own unguessable id, so a picture is as private as its address;
/// it is not hidden when its product is unpublished.
/// </summary>
internal sealed class ImageStorefrontEndpoints : IStorefrontEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder storefront)
    {
        storefront.MapGet("/guest/product-images/{imageId:guid}", async (Guid imageId, int? width, HttpContext http, IProductImageService svc, CancellationToken ct) =>
            {
                var file = await svc.OpenAsync(imageId, width, ct);
                if (file is null) return Results.NotFound();
                // The bytes behind an id and a size never change, so they can be cached hard and revalidated by the tag.
                http.Response.Headers.ETag = file.ETag;
                http.Response.Headers.CacheControl = "public, max-age=86400";
                http.Response.Headers["X-Content-Type-Options"] = "nosniff";
                if (http.Request.Headers.IfNoneMatch.Contains(file.ETag))
                {
                    await file.Content.DisposeAsync();
                    return Results.StatusCode(StatusCodes.Status304NotModified);
                }
                return Results.Stream(file.Content, file.ContentType);
            })
            .AllowAnonymous().WithTags("Storefront images");
    }
}
