using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace PiranhaCommerce.Customers.SocialSignIn;

/// <summary>Where a provider's keys come from. The default fetches its OpenID Connect configuration over https and keeps it; tests replace it.</summary>
public interface IOidcConfigurationSource
{
    IConfigurationManager<OpenIdConnectConfiguration> For(string authority);
}
