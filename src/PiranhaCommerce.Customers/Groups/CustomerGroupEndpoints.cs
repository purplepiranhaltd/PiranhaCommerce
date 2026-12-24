using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Customers;

internal sealed class CustomerGroupEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        var groups = api.MapGroup("/customer-groups").WithTags("Customer groups").RequirePermission(Permissions.CustomersView);

        groups.MapGet("/", async (ICustomerGroupService svc, CancellationToken ct) => Results.Ok(await svc.ListAsync(ct)));
        groups.MapGet("/{id:guid}", async (Guid id, ICustomerGroupService svc, CancellationToken ct) =>
            await svc.GetAsync(id, ct) is { } g ? Results.Ok(g) : Results.NotFound());
        groups.MapPost("/", async (CustomerGroupInput input, ICustomerGroupService svc, CancellationToken ct) =>
            {
                var created = await svc.CreateAsync(input, ct);
                return Results.Created($"/api/v1/customer-groups/{created.Id}", created);
            }).RequirePermission(Permissions.CustomersManage);
        groups.MapPut("/{id:guid}", async (Guid id, CustomerGroupInput input, ICustomerGroupService svc, CancellationToken ct) =>
            await svc.UpdateAsync(id, input, ct) is { } g ? Results.Ok(g) : Results.NotFound()).RequirePermission(Permissions.CustomersManage);
        groups.MapDelete("/{id:guid}", async (Guid id, ICustomerGroupService svc, CancellationToken ct) =>
            await svc.DeleteAsync(id, ct) ? Results.NoContent() : Results.NotFound()).RequirePermission(Permissions.CustomersManage);

        groups.MapGet("/{id:guid}/members", async (Guid id, int? page, int? pageSize, ICustomerGroupService svc, CancellationToken ct) =>
            await svc.ListMembersAsync(id, page, pageSize, ct) is { } list ? Results.Ok(list) : Results.NotFound());
        groups.MapPut("/{id:guid}/members/{customerId:guid}", async (Guid id, Guid customerId, HttpContext http, ICustomerGroupService svc, CancellationToken ct) =>
            await svc.AddMemberAsync(id, customerId, http.User.FindFirst("email")?.Value, ct) is { } m ? Results.Ok(m) : Results.NotFound()).RequirePermission(Permissions.CustomersManage);
        groups.MapDelete("/{id:guid}/members/{customerId:guid}", async (Guid id, Guid customerId, ICustomerGroupService svc, CancellationToken ct) =>
            await svc.RemoveMemberAsync(id, customerId, ct) ? Results.NoContent() : Results.NotFound()).RequirePermission(Permissions.CustomersManage);

        api.MapGet("/customers/{id:guid}/groups", async (Guid id, ICustomerGroupService svc, CancellationToken ct) =>
            await svc.GroupsOfAsync(id, ct) is { } list ? Results.Ok(list) : Results.NotFound()).WithTags("Customer groups").RequirePermission(Permissions.CustomersView);
    }
}
