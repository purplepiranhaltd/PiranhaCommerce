using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Api;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// Shopping and checking out without an account. A guest basket is an ordinary basket with no owner, and knowing its id is the whole of the
/// proof (as for claiming one), so the routes touch only baskets that have no owner: a signed-in shopper's basket answers 404 here. Creating
/// one is rate limited per client. Placing the order needs an email address, and the order belongs to no customer.
/// </summary>
internal sealed class GuestStorefrontEndpoints : IStorefrontEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder storefront)
    {
        var guest = storefront.MapGroup("/guest/baskets").WithTags("Guest baskets").AllowAnonymous();

        guest.MapPost("/", async (IBasketService svc, CancellationToken ct) =>
        {
            var created = await svc.CreateAsync(new BasketCreateInput(), ct);
            return Results.Created($"/api/v1/storefront/guest/baskets/{created.Id}", created);
        });

        guest.MapGet("/{id:guid}", async (Guid id, IBasketService svc, IGuestBasketService guests, CancellationToken ct) =>
            await guests.IsGuestBasketAsync(id, ct) && await svc.GetAsync(id, ct) is { } b ? Results.Ok(b) : Results.NotFound());

        guest.MapPut("/{id:guid}/lines/{productId:guid}", async (Guid id, Guid productId, BasketLineInput input, IBasketService svc, IGuestBasketService guests, CancellationToken ct) =>
            await guests.IsGuestBasketAsync(id, ct) && await svc.SetLineAsync(id, productId, input, ct) is { } b ? Results.Ok(b) : Results.NotFound());

        guest.MapDelete("/{id:guid}/lines/{productId:guid}", async (Guid id, Guid productId, IBasketService svc, IGuestBasketService guests, CancellationToken ct) =>
            await guests.IsGuestBasketAsync(id, ct) && await svc.SetLineAsync(id, productId, new BasketLineInput { Quantity = 0 }, ct) is { } b ? Results.Ok(b) : Results.NotFound());

        guest.MapPost("/{id:guid}/promo", async (Guid id, CodeInput input, IBasketService svc, IGuestBasketService guests, CancellationToken ct) =>
            await guests.IsGuestBasketAsync(id, ct) && await svc.SetPromotionAsync(id, input.Code, ct) is { } b ? Results.Ok(b) : Results.NotFound());

        guest.MapDelete("/{id:guid}/promo", async (Guid id, IBasketService svc, IGuestBasketService guests, CancellationToken ct) =>
            await guests.IsGuestBasketAsync(id, ct) && await svc.SetPromotionAsync(id, null, ct) is { } b ? Results.Ok(b) : Results.NotFound());

        guest.MapPost("/{id:guid}/voucher", async (Guid id, CodeInput input, IBasketService svc, IGuestBasketService guests, CancellationToken ct) =>
            await guests.IsGuestBasketAsync(id, ct) && await svc.SetVoucherAsync(id, input.Code, ct) is { } b ? Results.Ok(b) : Results.NotFound());

        guest.MapDelete("/{id:guid}/voucher", async (Guid id, IBasketService svc, IGuestBasketService guests, CancellationToken ct) =>
            await guests.IsGuestBasketAsync(id, ct) && await svc.SetVoucherAsync(id, null, ct) is { } b ? Results.Ok(b) : Results.NotFound());

        guest.MapGet("/{id:guid}/shipping-options", async (Guid id, string countryCode, string? postalCode, IBasketService svc, IGuestBasketService guests, CancellationToken ct) =>
            await guests.IsGuestBasketAsync(id, ct) && await svc.ShippingOptionsAsync(id, countryCode, postalCode, ct) is { } o ? Results.Ok(o) : Results.NotFound());

        guest.MapPost("/{id:guid}/quote", async (Guid id, QuoteInput input, IBasketService svc, IGuestBasketService guests, CancellationToken ct) =>
            await guests.IsGuestBasketAsync(id, ct) && await svc.QuoteAsync(id, input, ct) is { } q ? Results.Ok(q) : Results.NotFound());

        guest.MapPost("/{id:guid}/checkout", async (Guid id, CheckoutInput input, IBasketService svc, IGuestBasketService guests, IOrderService orders,
                Microsoft.Extensions.Options.IOptions<EcommerceOptions> options, CancellationToken ct) =>
            {
                if (!await guests.IsGuestBasketAsync(id, ct)) return Results.NotFound();
                if (!options.Value.AllowGuestCheckout)
                    return Results.Problem(title: "Sign in to check out", detail: "This shop does not take orders without an account.", statusCode: StatusCodes.Status403Forbidden);
                input.CustomerId = null; // whatever the caller sent is dropped: a guest order belongs to no customer
                return await orders.CheckoutAsync(id, input, null, ct) is { } o ? Results.Ok(o) : Results.NotFound();
            });
    }
}
