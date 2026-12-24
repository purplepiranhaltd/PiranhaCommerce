using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Customers.SocialSignIn;

internal sealed class SocialApiEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        var customers = api.MapGroup("/customers").WithTags("Customers").RequirePermission(Permissions.CustomersView);

        customers.MapGet("/{id:guid}/social", async (Guid id, ISocialSignInAdminService svc, PiranhaCommerceDbContext db, CancellationToken ct) =>
            await db.Set<Customer>().AnyAsync(c => c.Id == id, ct) ? Results.Ok(await svc.ListAsync(id, ct)) : Results.NotFound());

        customers.MapDelete("/{id:guid}/social/{provider}", async (Guid id, string provider, HttpContext http, ISocialSignInAdminService svc, CancellationToken ct) =>
                await svc.UnlinkAsync(id, provider, http.User.FindFirst("email")?.Value, ct) ? Results.NoContent() : Results.NotFound())
            .RequirePermission(Permissions.CustomersManage);
    }
}
