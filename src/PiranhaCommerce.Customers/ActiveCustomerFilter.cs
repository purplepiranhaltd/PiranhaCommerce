using Microsoft.AspNetCore.Http;

namespace PiranhaCommerce.Customers;

/// <summary>
/// Refuses a shopper token whose customer is gone or deactivated. A token stays valid until it expires, so this makes
/// deactivating a customer take effect at once instead of up to an hour later.
/// </summary>
public sealed class ActiveCustomerFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        if (http.User.CustomerId() is not { } id) return Results.Unauthorized();
        var accounts = (ICustomerAccountService)http.RequestServices.GetService(typeof(ICustomerAccountService))!;
        if (!await accounts.IsSessionCurrentAsync(id, http.User.SessionVersion(), http.RequestAborted)) return Results.Unauthorized();
        return await next(context);
    }
}
