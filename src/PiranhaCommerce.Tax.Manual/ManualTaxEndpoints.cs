using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Tax.Manual;

internal sealed class ManualTaxEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        var tax = api.MapGroup("/tax-manual/rates").WithTags("Tax").RequirePermission(Permissions.Access);

        tax.MapGet("/", async (ITaxRateService svc, CancellationToken ct) => Results.Ok(await svc.ListAsync(ct)));

        tax.MapPost("/", async (TaxRuleInput input, ITaxRateService svc, CancellationToken ct) =>
            {
                var r = await svc.CreateAsync(input, ct);
                return Results.Created($"/api/v1/tax-manual/rates/{r.Id}", r);
            })
            .RequirePermission(Permissions.SettingsManage);

        tax.MapPut("/{id:guid}", async (Guid id, TaxRuleInput input, ITaxRateService svc, CancellationToken ct) =>
                await svc.UpdateAsync(id, input, ct) is { } r ? Results.Ok(r) : Results.NotFound())
            .RequirePermission(Permissions.SettingsManage);

        tax.MapDelete("/{id:guid}", async (Guid id, ITaxRateService svc, CancellationToken ct) =>
                await svc.DeleteAsync(id, ct) ? Results.NoContent() : Results.NotFound())
            .RequirePermission(Permissions.SettingsManage);
    }
}
