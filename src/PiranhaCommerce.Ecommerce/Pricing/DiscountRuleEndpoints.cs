using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

internal sealed class DiscountRuleEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        var g = api.MapGroup("/promotions/discounts").WithTags("Discounts").RequirePermission(Permissions.CatalogView);
        g.MapGet("/", async (IDiscountRuleService svc, CancellationToken ct) => Results.Ok(await svc.ListAsync(ct)));
        g.MapGet("/{id:guid}", async (Guid id, IDiscountRuleService svc, CancellationToken ct) =>
            await svc.GetAsync(id, ct) is { } r ? Results.Ok(r) : Results.NotFound());
        g.MapPost("/", async (DiscountRuleInput input, IDiscountRuleService svc, CancellationToken ct) =>
        {
            var created = await svc.CreateAsync(input, ct);
            return Results.Created($"/api/v1/promotions/discounts/{created.Id}", created);
        }).RequirePermission(Permissions.PricesManage);
        g.MapPut("/{id:guid}", async (Guid id, DiscountRuleInput input, IDiscountRuleService svc, CancellationToken ct) =>
            await svc.UpdateAsync(id, input, ct) is { } r ? Results.Ok(r) : Results.NotFound()).RequirePermission(Permissions.PricesManage);
        g.MapDelete("/{id:guid}", async (Guid id, IDiscountRuleService svc, CancellationToken ct) =>
            await svc.DeleteAsync(id, ct) ? Results.NoContent() : Results.NotFound()).RequirePermission(Permissions.PricesManage);
    }
}
