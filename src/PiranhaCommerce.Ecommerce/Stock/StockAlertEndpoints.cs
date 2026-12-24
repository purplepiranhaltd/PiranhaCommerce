using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce;

internal sealed class StockAlertEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        var g = api.MapGroup("/stock-alerts").WithTags("Back-in-stock requests").RequirePermission(Permissions.CatalogView);
        g.MapGet("/demand", async (IStockAlertService svc, CancellationToken ct) => Results.Ok(await svc.DemandAsync(ct)));
        g.MapGet("/", async (Guid? productId, int? page, int? pageSize, IStockAlertService svc, CancellationToken ct) => Results.Ok(await svc.ListAsync(productId, page, pageSize, ct)));
        g.MapDelete("/{id:guid}", async (Guid id, IStockAlertService svc, CancellationToken ct) =>
            await svc.DeleteAsync(id, ct) ? Results.NoContent() : Results.NotFound()).RequirePermission(Permissions.CatalogEdit);
    }
}
