using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Api.Auth;

public sealed class JwtTokenService(IOptions<PiranhaCommerceJwtOptions> options, IOptions<StaffSecurityOptions> security, UserManager<PiranhaCommerceUser> users, ICredentialChecker credentials)
{
    public static SymmetricSecurityKey GetKey(PiranhaCommerceJwtOptions o)
    {
        if (string.IsNullOrEmpty(o.SigningKey) || o.SigningKey.Length < 32)
            throw new InvalidOperationException($"{PiranhaCommerceJwtOptions.SectionName}:SigningKey must be configured with at least 32 characters.");
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(o.SigningKey));
    }

    /// <summary>Returns null when credentials are invalid, the user is inactive or locked out (all look the same to the caller).</summary>
    public async Task<TokenResponse?> IssueAsync(TokenRequest request, CancellationToken ct = default) => (await IssueWithStatusAsync(request, ct)).Token;

    /// <summary>As <see cref="IssueAsync"/>, and says why there is no token, so the endpoint can tell a caller that a two-factor code is needed.</summary>
    public async Task<(TokenResponse? Token, CredentialStatus Status)> IssueWithStatusAsync(TokenRequest request, CancellationToken ct = default)
    {
        var check = await credentials.CheckAsync(request.Email, request.Password, request.Code, ct);
        if (check.User is not { } user) return (null, check.Status);
        // Compulsory two-factor: the API has nowhere to set it up, so a person who has not done so in the admin gets no token.
        if (security.Value.RequireTwoFactor && !user.TwoFactorEnabled) return (null, CredentialStatus.TwoFactorSetupRequired);

        var o = options.Value;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email ?? ""),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };
        claims.AddRange((await users.GetRolesAsync(user)).Select(r => new Claim("role", r)));

        var expires = DateTime.UtcNow.AddMinutes(o.LifetimeMinutes);
        var token = new JwtSecurityToken(o.Issuer, o.Audience, claims, expires: expires,
            signingCredentials: new SigningCredentials(GetKey(o), SecurityAlgorithms.HmacSha256));

        return (new TokenResponse(new JwtSecurityTokenHandler().WriteToken(token), "Bearer", o.LifetimeMinutes * 60), CredentialStatus.Valid);
    }
}
