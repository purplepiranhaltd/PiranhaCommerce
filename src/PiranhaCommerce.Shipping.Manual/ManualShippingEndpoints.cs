using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Shipping.Manual;

internal sealed class ManualShippingEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        var rates = api.MapGroup("/shipping-manual/methods/{id:guid}/rates").WithTags("Shipping").RequirePermission(Permissions.Access);
        rates.MapGet("/", async (Guid id, IManualShippingRateService svc, CancellationToken ct) =>
            await svc.GetRatesAsync(id, ct) is { } r ? Results.Ok(r) : Results.NotFound());
        rates.MapPut("/", async (Guid id, ManualShippingRatesInput input, IManualShippingRateService svc, CancellationToken ct) =>
                await svc.SetRatesAsync(id, input, ct) is { } r ? Results.Ok(r) : Results.NotFound())
            .RequirePermission(Permissions.SettingsManage);
    }
}
