using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using PiranhaCommerce.Api;
using PiranhaCommerce.Api.Auth;
using PiranhaCommerce.Core.Validation;

namespace PiranhaCommerce.Customers.SocialSignIn;

internal sealed class SocialStorefrontEndpoints : IStorefrontEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder storefront)
    {
        var auth = storefront.MapGroup("/auth/external").WithTags("Storefront social sign-in");

        // What the shop offers, so an app knows which buttons to show.
        auth.MapGet("/", (ISocialSignInService social) => Results.Ok(social.Providers)).AllowAnonymous();

        auth.MapPost("/{provider}", async (string provider, ExternalSignInInput input, ISocialSignInService social, ICustomerTokenIssuer tokens, ICustomerRefreshService refresh, HttpContext http, CancellationToken ct) =>
        {
            ModelValidator.ValidateOrThrow(input);
            var r = await social.SignInAsync(provider, input.IdToken, input.Nonce, input.Code, ct);
            if (r is { Outcome: SocialOutcome.SignedIn, SignIn: { CustomerId: { } id, Email: { } email } si })
            {
                var issued = await refresh.IssueRefreshTokenAsync(id, si.SessionVersion, http.Request.Headers.UserAgent.ToString(), ct);
                return Results.Ok(tokens.Issue(id, email, si.SessionVersion, issued?.SessionId) with { RefreshToken = issued?.Token });
            }
            return Failure(r);
        }).AllowAnonymous();

        var me = storefront.MapGroup("/me/external").WithTags("Storefront social sign-in").AddEndpointFilter<ActiveCustomerFilter>();

        me.MapGet("/", async (ClaimsPrincipal user, ISocialSignInService social, CancellationToken ct) => Results.Ok(await social.LinkedAsync(user.CustomerId()!.Value, ct)));

        // Adds a social account to the signed-in shopper. Nothing about the two emails is compared: the shopper is proven by their shop session
        // and the social account by its token, and the provider's own id is what gets stored.
        me.MapPost("/{provider}", async (string provider, ExternalLinkInput input, ClaimsPrincipal user, ISocialSignInService social, CancellationToken ct) =>
        {
            ModelValidator.ValidateOrThrow(input);
            var r = await social.LinkAsync(user.CustomerId()!.Value, provider, input.IdToken, input.Nonce, ct);
            return r.Outcome != SocialOutcome.SignedIn ? Failure(r) : r.Unchanged ? Results.Ok(r.Linked) : Results.Created("/api/v1/storefront/me/external", r.Linked);
        });

        // Removing one is always allowed: the shopper can always choose a password with "forgot password", their address being the proof.
        me.MapDelete("/{provider}", async (string provider, ClaimsPrincipal user, ISocialSignInService social, CancellationToken ct) =>
            await social.UnlinkAsync(user.CustomerId()!.Value, provider, ct) ? Results.NoContent() : Results.NotFound());
    }

    private static IResult Failure(SocialSignInOutcome r) => r.Outcome switch
    {
        SocialOutcome.UnknownProvider => Results.NotFound(new { error = "unknown_provider" }),
        SocialOutcome.InvalidToken => Results.Json(new { error = "invalid_token" }, statusCode: StatusCodes.Status401Unauthorized),
        SocialOutcome.NoEmail => Results.Json(new { error = "no_email", message = r.Message }, statusCode: StatusCodes.Status400BadRequest),
        SocialOutcome.AccountExists => Results.Json(new { error = "account_exists", message = r.Message }, statusCode: StatusCodes.Status409Conflict),
        SocialOutcome.AlreadyLinked => Results.Json(new { error = "already_linked", message = r.Message }, statusCode: StatusCodes.Status409Conflict),
        SocialOutcome.ProviderAlreadyLinked => Results.Json(new { error = "provider_already_linked", message = r.Message }, statusCode: StatusCodes.Status409Conflict),
        SocialOutcome.SignUpDisabled => Results.Json(new { error = "sign_up_disabled", message = r.Message }, statusCode: StatusCodes.Status403Forbidden),
        SocialOutcome.EmailNotVerifiedByProvider => Results.Json(new { error = "email_not_verified_by_provider", message = r.Message }, statusCode: StatusCodes.Status403Forbidden),
        SocialOutcome.EmailNotVerified => Results.Json(new { error = "email_not_verified" }, statusCode: StatusCodes.Status403Forbidden),
        SocialOutcome.TwoFactorRequired => Results.Json(new { error = "two_factor_required", message = r.Message }, statusCode: StatusCodes.Status401Unauthorized),
        SocialOutcome.TwoFactorSetupRequired => Results.Json(new { error = "two_factor_setup_required", setupToken = r.SignIn?.SetupToken, message = r.Message }, statusCode: StatusCodes.Status403Forbidden),
        _ => Results.Unauthorized(),
    };
}
