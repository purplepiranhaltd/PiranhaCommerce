using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace PiranhaCommerce.Api;

/// <summary>Names the OpenAPI document and says how callers sign in, so the API reference page can send a token.</summary>
internal sealed class ApiDocumentTransformer : IOpenApiDocumentTransformer
{
    public const string BearerScheme = "Bearer";

    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info.Title = "PiranhaCommerce API";
        document.Info.Description =
            "Staff and system endpoints are under `/api/v1`; shopper endpoints are under `/api/v1/storefront`.\n\n" +
            "Get a staff token with `POST /api/v1/auth/token` (or a shopper token with `POST /api/v1/storefront/auth/token`) and send it as `Authorization: Bearer <token>`. " +
            "An API key (`pck_...`) can be sent the same way for staff endpoints. Each endpoint needs the permission it names; a shopper token only opens the storefront endpoints.";

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[BearerScheme] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "A staff token or API key for `/api/v1`, or a shopper token for `/api/v1/storefront`.",
        };
        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(BearerScheme, document)] = [] });
        return Task.CompletedTask;
    }
}

/// <summary>Marks the endpoints anyone may call (sign in, register) as needing no token, so the reference page does not ask for one.</summary>
internal sealed class ApiOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (context.Description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any()) operation.Security = [];
        return Task.CompletedTask;
    }
}
