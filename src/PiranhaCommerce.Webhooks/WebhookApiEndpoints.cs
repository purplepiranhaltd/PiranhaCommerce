using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Webhooks;

internal sealed class WebhookApiEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        // Addresses, delivery logs and signing keys: administrators only, for reading as well.
        var g = api.MapGroup("/webhooks").WithTags("Webhooks").RequirePermission(Permissions.WebhooksManage);
        g.MapGet("/event-types", (IWebhookService svc) => Results.Ok(svc.EventTypes()));
        g.MapGet("/", async (IWebhookService svc, CancellationToken ct) => Results.Ok(await svc.ListAsync(ct)));
        g.MapGet("/{id:guid}", async (Guid id, IWebhookService svc, CancellationToken ct) => await svc.GetAsync(id, ct) is { } e ? Results.Ok(e) : Results.NotFound());
        g.MapPost("/", async (WebhookEndpointInput input, IWebhookService svc, CancellationToken ct) =>
        {
            var created = await svc.CreateAsync(input, ct);
            return Results.Created($"/api/v1/webhooks/{created.Id}", created);
        });
        g.MapPut("/{id:guid}", async (Guid id, WebhookEndpointInput input, IWebhookService svc, CancellationToken ct) =>
            await svc.UpdateAsync(id, input, ct) is { } e ? Results.Ok(e) : Results.NotFound());
        g.MapDelete("/{id:guid}", async (Guid id, IWebhookService svc, CancellationToken ct) => await svc.DeleteAsync(id, ct) ? Results.NoContent() : Results.NotFound());
        g.MapPost("/{id:guid}/rotate-secret", async (Guid id, IWebhookService svc, CancellationToken ct) =>
            await svc.RotateSecretAsync(id, ct) is { } e ? Results.Ok(e) : Results.NotFound());
        g.MapPost("/{id:guid}/test", async (Guid id, IWebhookDispatcher dispatcher, CancellationToken ct) =>
            await dispatcher.SendTestAsync(id, ct) is { } d ? Results.Ok(d) : Results.NotFound());
        g.MapGet("/{id:guid}/deliveries", async (Guid id, WebhookDeliveryStatus? status, int? page, int? pageSize, IWebhookService svc, CancellationToken ct) =>
            await svc.ListDeliveriesAsync(id, status, page, pageSize, ct) is { } list ? Results.Ok(list) : Results.NotFound());
        api.MapPost("/webhook-deliveries/{id:guid}/redeliver", async (Guid id, IWebhookService svc, CancellationToken ct) =>
            await svc.RedeliverAsync(id, ct) is { } d ? Results.Ok(d) : Results.NotFound()).RequirePermission(Permissions.WebhooksManage).WithTags("Webhooks");
    }
}
