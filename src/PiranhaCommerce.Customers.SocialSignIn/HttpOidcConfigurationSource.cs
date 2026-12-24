using System.Collections.Concurrent;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace PiranhaCommerce.Customers.SocialSignIn;

internal sealed class HttpOidcConfigurationSource : IOidcConfigurationSource
{
    private readonly ConcurrentDictionary<string, IConfigurationManager<OpenIdConnectConfiguration>> _managers = new();

    public IConfigurationManager<OpenIdConnectConfiguration> For(string authority) => _managers.GetOrAdd(authority, a =>
        new ConfigurationManager<OpenIdConnectConfiguration>(
            a.TrimEnd('/') + "/.well-known/openid-configuration", new OpenIdConnectConfigurationRetriever(), new HttpDocumentRetriever { RequireHttps = true }));
}
