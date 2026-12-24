using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Api;
using PiranhaCommerce.Customers;

namespace PiranhaCommerce.Ecommerce;

internal sealed class ReviewStorefrontEndpoints : IStorefrontEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder storefront)
    {
        // Anyone may read approved reviews.
        storefront.MapGet("/products/{productId:guid}/reviews", async (Guid productId, int? page, int? pageSize, ClaimsPrincipal user, IReviewService svc, CancellationToken ct) =>
            await svc.ListPublicAsync(productId, page, pageSize, user.CustomerId(), ct) is { } r ? Results.Ok(r) : Results.NotFound()).AllowAnonymous().WithTags("Storefront reviews");
        storefront.MapGet("/products/{productId:guid}/review-summary", async (Guid productId, IReviewService svc, CancellationToken ct) =>
            await svc.SummaryAsync(productId, ct) is { } r ? Results.Ok(r) : Results.NotFound()).AllowAnonymous().WithTags("Storefront reviews");

        // Writing needs a signed-in shopper, and only ever touches their own reviews.
        var mine = storefront.MapGroup("/reviews").WithTags("Storefront reviews").AddEndpointFilter<ActiveCustomerFilter>();
        mine.MapGet("/", async (ClaimsPrincipal user, IReviewService svc, CancellationToken ct) => Results.Ok(await svc.ListOwnAsync(user.CustomerId()!.Value, ct)));
        mine.MapPost("/", async (ReviewInput input, ClaimsPrincipal user, IReviewService svc, CancellationToken ct) =>
        {
            var r = await svc.CreateAsync(user.CustomerId()!.Value, input, ct);
            return Results.Created($"/api/v1/storefront/reviews/{r.Id}", r);
        });
        mine.MapPut("/{id:guid}", async (Guid id, ReviewUpdateInput input, ClaimsPrincipal user, IReviewService svc, CancellationToken ct) =>
            await svc.UpdateOwnAsync(user.CustomerId()!.Value, id, input, ct) is { } r ? Results.Ok(r) : Results.NotFound());
        mine.MapPut("/{id:guid}/helpful", async (Guid id, ClaimsPrincipal user, IReviewService svc, CancellationToken ct) =>
            await svc.SetHelpfulAsync(user.CustomerId()!.Value, id, true, ct) is { } r ? Results.Ok(r) : Results.NotFound());
        mine.MapDelete("/{id:guid}/helpful", async (Guid id, ClaimsPrincipal user, IReviewService svc, CancellationToken ct) =>
            await svc.SetHelpfulAsync(user.CustomerId()!.Value, id, false, ct) is { } r ? Results.Ok(r) : Results.NotFound());
        mine.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal user, IReviewService svc, CancellationToken ct) =>
            await svc.DeleteOwnAsync(user.CustomerId()!.Value, id, ct) ? Results.NoContent() : Results.NotFound());
    }
}
