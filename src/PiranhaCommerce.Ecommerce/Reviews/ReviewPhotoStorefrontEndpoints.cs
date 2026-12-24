using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Api;
using PiranhaCommerce.Customers;

namespace PiranhaCommerce.Ecommerce;

internal sealed class ReviewPhotoStorefrontEndpoints : IStorefrontEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder storefront)
    {
        // A photo is only reachable by its address while its review is approved, unlike a product picture: it is a shopper's upload that staff have not yet read.
        storefront.MapGet("/guest/review-photos/{photoId:guid}", async (Guid photoId, int? width, HttpContext http, IReviewPhotoService svc, CancellationToken ct) =>
                await ReviewPhotoEndpoints.Send(await svc.OpenPublicAsync(photoId, width, ct), http, "public, max-age=3600"))
            .AllowAnonymous().WithTags("Storefront reviews");

        var mine = storefront.MapGroup("/reviews/{reviewId:guid}/photos").WithTags("Storefront reviews").AddEndpointFilter<ActiveCustomerFilter>();
        mine.MapPost("/", async (Guid reviewId, IFormFile file, ClaimsPrincipal user, IReviewPhotoService svc, CancellationToken ct) =>
        {
            await using var stream = file.OpenReadStream();
            return await svc.AddAsync(user.CustomerId()!.Value, reviewId, stream, file.FileName, ct) is { } p
                ? Results.Created($"/api/v1/storefront/reviews/{reviewId}/photos/{p.Id}", p) : Results.NotFound();
        }).DisableAntiforgery();
        mine.MapGet("/{photoId:guid}", async (Guid reviewId, Guid photoId, int? width, HttpContext http, ClaimsPrincipal user, IReviewPhotoService svc, CancellationToken ct) =>
            await ReviewPhotoEndpoints.Send(await svc.OpenOwnAsync(user.CustomerId()!.Value, photoId, width, ct), http, "private, no-store"));
        mine.MapDelete("/{photoId:guid}", async (Guid reviewId, Guid photoId, ClaimsPrincipal user, IReviewPhotoService svc, CancellationToken ct) =>
            await svc.DeleteOwnAsync(user.CustomerId()!.Value, reviewId, photoId, ct) ? Results.NoContent() : Results.NotFound());
    }
}
