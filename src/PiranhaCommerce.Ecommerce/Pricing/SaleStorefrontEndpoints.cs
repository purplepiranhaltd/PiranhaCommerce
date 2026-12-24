using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Api;

namespace PiranhaCommerce.Ecommerce;

/// <summary>Prices for anyone, signed in or not: the regular price and any sale price. (Signed-in shoppers use <c>/storefront/prices</c>, which also applies their groups.)</summary>
internal sealed class SaleStorefrontEndpoints : IStorefrontEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder storefront) =>
        storefront.MapGet("/guest/prices", async (Guid[]? productIds, string? countryCode, IGroupPricingService svc, CancellationToken ct) =>
                Results.Ok(await svc.PricesAsync(null, productIds ?? [], countryCode, ct)))
            .AllowAnonymous().WithTags("Storefront prices");
}
