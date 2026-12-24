using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Api;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

internal sealed class ReviewPhotoEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        // Staff see any photo, so they can look before approving; they can take one off without rejecting the whole review.
        var g = api.MapGroup("/reviews/{reviewId:guid}/photos").WithTags("Reviews").RequirePermission(Permissions.CustomersView);
        g.MapGet("/{photoId:guid}", async (Guid reviewId, Guid photoId, int? width, HttpContext http, IReviewPhotoService svc, CancellationToken ct) =>
            await Send(await svc.OpenAnyAsync(photoId, width, ct), http, "private, no-store"));
        g.MapDelete("/{photoId:guid}", async (Guid reviewId, Guid photoId, IReviewPhotoService svc, CancellationToken ct) =>
            await svc.DeleteAsync(reviewId, photoId, ct) ? Results.NoContent() : Results.NotFound()).RequirePermission(Permissions.ReviewsModerate);
    }

    internal static async Task<IResult> Send(ImageFile? file, HttpContext http, string cacheControl)
    {
        if (file is null) return Results.NotFound();
        http.Response.Headers.ETag = file.ETag;
        http.Response.Headers.CacheControl = cacheControl;
        http.Response.Headers["X-Content-Type-Options"] = "nosniff";
        if (http.Request.Headers.IfNoneMatch.Contains(file.ETag))
        {
            await file.Content.DisposeAsync();
            return Results.StatusCode(StatusCodes.Status304NotModified);
        }
        return Results.Stream(file.Content, file.ContentType);
    }
}
