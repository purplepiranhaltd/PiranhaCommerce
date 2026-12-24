using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Api;
using PiranhaCommerce.Customers;

namespace PiranhaCommerce.Ecommerce;

/// <summary>The signed-in shopper's own prices. The customer is always the one in the token.</summary>
internal sealed class GroupPricingStorefrontEndpoints : IStorefrontEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder storefront)
    {
        storefront.MapGet("/prices", async (Guid[]? productIds, string? countryCode, System.Security.Claims.ClaimsPrincipal user, IGroupPricingService svc, CancellationToken ct) =>
                Results.Ok(await svc.PricesAsync(user.CustomerId(), productIds ?? [], countryCode, ct)))
            .WithTags("Storefront prices").AddEndpointFilter<ActiveCustomerFilter>();
    }
}
