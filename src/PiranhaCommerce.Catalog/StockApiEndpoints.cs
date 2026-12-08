using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Catalog;

internal sealed class StockApiEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/products/{productId:guid}/stock").WithTags("Stock").RequirePermission(Permissions.CatalogView);

        group.MapGet("/", async (Guid productId, IStockService svc, CancellationToken ct) =>
            await svc.GetLevelAsync(productId, ct) is { } l ? Results.Ok(l) : Results.NotFound());

        group.MapGet("/movements", async (Guid productId, int? page, int? pageSize, IStockService svc, CancellationToken ct) =>
            await svc.ListMovementsAsync(productId, page, pageSize, ct) is { } r ? Results.Ok(r) : Results.NotFound());

        // Refused (403) at a location where the caller does not hold the permission.
        group.MapPost("/adjustments", async (Guid productId, StockAdjustmentInput input, HttpContext http, IStockService svc, CancellationToken ct) =>
                await svc.AdjustAsync(productId, input, http.User.ForStaff().Name, ct) is { } r ? Results.Ok(r) : Results.NotFound())
            .RequirePermission(Permissions.StockAdjust);

        // Products below zero at any location: the "recount needed" report.
        api.MapGet("/stock/negative", async (IStockService svc, CancellationToken ct) => Results.Ok(await svc.ListNegativeAsync(ct)))
            .WithTags("Stock").RequirePermission(Permissions.CatalogView);

        // Products with a threshold or less on hand (default 5): the "reorder" report.
        api.MapGet("/stock/low", async (decimal? threshold, IStockService svc, CancellationToken ct) => Results.Ok(await svc.ListLowAsync(threshold ?? 5m, ct)))
            .WithTags("Stock").RequirePermission(Permissions.CatalogView);

        // Locations are deactivated rather than deleted: the ledger refers to them.
        var locations = api.MapGroup("/stock-locations").WithTags("Stock locations").RequirePermission(Permissions.CatalogView);

        locations.MapGet("/", async (IStockLocationService svc, CancellationToken ct) => Results.Ok(await svc.ListAsync(ct)));

        locations.MapGet("/{id:guid}", async (Guid id, IStockLocationService svc, CancellationToken ct) =>
            await svc.GetAsync(id, ct) is { } l ? Results.Ok(l) : Results.NotFound());

        locations.MapPost("/", async (StockLocationInput input, IStockLocationService svc, CancellationToken ct) =>
            {
                var created = await svc.CreateAsync(input, ct);
                return Results.Created($"/api/v1/stock-locations/{created.Id}", created);
            })
            .RequirePermission(Permissions.StockAdjust);

        locations.MapPut("/{id:guid}", async (Guid id, StockLocationInput input, IStockLocationService svc, CancellationToken ct) =>
                await svc.UpdateAsync(id, input, ct) is { } l ? Results.Ok(l) : Results.NotFound())
            .RequirePermission(Permissions.StockAdjust);
    }
}
