using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Api;
using PiranhaCommerce.Customers;

namespace PiranhaCommerce.Ecommerce;

internal sealed class StockAlertStorefrontEndpoints : IStorefrontEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder storefront)
    {
        // Anyone may ask (a guest gives an email address); a signed-in shopper's request is also tied to their account.
        storefront.MapPost("/stock-alerts", async (StockAlertInput input, ClaimsPrincipal user, IStockAlertService svc, CancellationToken ct) =>
        {
            await svc.SubscribeAsync(input, user.CustomerId(), ct);
            return Results.NoContent();
        }).AllowAnonymous().WithTags("Storefront back-in-stock");
        storefront.MapDelete("/stock-alerts/{token}", async (string token, IStockAlertService svc, CancellationToken ct) =>
            await svc.UnsubscribeAsync(token, ct) ? Results.NoContent() : Results.NotFound()).AllowAnonymous().WithTags("Storefront back-in-stock");
    }
}
