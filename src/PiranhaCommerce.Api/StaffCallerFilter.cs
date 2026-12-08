using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Api;

/// <summary>
/// Tells the services which member of staff (or API key) is calling, so that rules about who may do what where hold on the API as they do in
/// the admin. A service treats an empty <see cref="StaffCaller"/> as the shop itself working, so every staff endpoint must pass through this.
/// </summary>
internal sealed class StaffCallerFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var caller = http.RequestServices.GetRequiredService<StaffCaller>();
        caller.UserId = StaffPermissionService.UserId(http.User);
        caller.IsAdministrator = (await http.RequestServices.GetRequiredService<StaffPermissionService>().GetAsync(http.User, http.RequestAborted)).IsAdministrator;
        return await next(context);
    }
}