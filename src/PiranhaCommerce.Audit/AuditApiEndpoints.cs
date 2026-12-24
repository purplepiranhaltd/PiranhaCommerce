using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Audit;

internal sealed class AuditApiEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api) =>
        // The log names staff and shows what they changed: administrators only.
        api.MapGet("/audit", async (int? page, int? pageSize, string? entityType, string? entityId, string? actor, DateOnly? from, DateOnly? to, IAuditService svc, CancellationToken ct) =>
                Results.Ok(await svc.ListAsync(page, pageSize, entityType, entityId, actor, from, to, ct)))
            .RequirePermission(Permissions.AuditView).WithTags("Audit");
}
