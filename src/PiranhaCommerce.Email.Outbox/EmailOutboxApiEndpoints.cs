using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Email.Outbox;

internal sealed class EmailOutboxApiEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        // Customers' addresses: staff who may change shop settings only, for reading as well.
        var g = api.MapGroup("/email/outbox").WithTags("Email").RequirePermission(Permissions.SettingsManage);
        g.MapGet("/", async (EmailOutboxStatus? status, int? page, int? pageSize, IEmailOutboxAdminService svc, CancellationToken ct) => Results.Ok(await svc.ListAsync(status, page, pageSize, ct)));
        g.MapPost("/{id:guid}/send-again", async (Guid id, IEmailOutboxAdminService svc, CancellationToken ct) => await svc.SendAgainAsync(id, ct) is { } m ? Results.Ok(m) : Results.NotFound());
        g.MapDelete("/{id:guid}", async (Guid id, IEmailOutboxAdminService svc, CancellationToken ct) => await svc.DeleteAsync(id, ct) ? Results.NoContent() : Results.NotFound());
    }
}
