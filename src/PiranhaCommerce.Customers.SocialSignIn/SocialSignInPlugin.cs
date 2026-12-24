using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Plugins;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Customers.SocialSignIn;

/// <summary>
/// Lets shoppers sign in with a Google, Microsoft, Apple or other OpenID Connect account. The app signs the shopper in at the provider and
/// sends the ID token here; the shop checks it and answers with its own token. Needs Customers. Does nothing until a provider is configured.
/// </summary>
public sealed class SocialSignInPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Customers.SocialSignIn", "Social sign-in", "0.1.0", "Shopper sign-in with Google, Microsoft, Apple or any OpenID Connect provider.");

    public IReadOnlyList<IPiranhaCommercePlugin> Requires { get; } = [new CustomersPlugin()];

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddOptions<SocialSignInOptions>().BindConfiguration(SocialSignInOptions.SectionName).ValidateOnStart();
        services.AddSingleton<IValidateOptions<SocialSignInOptions>, SocialSignInOptionsValidator>();
        services.TryAddSingleton<IOidcConfigurationSource, HttpOidcConfigurationSource>();
        services.TryAddSingleton<IExternalIdentityVerifier, OidcIdentityVerifier>();
        services.AddSingleton<IModelContributor, SocialModelContributor>();
        services.AddScoped<ISocialSignInService, SocialSignInService>();
        services.AddScoped<ISocialSignInAdminService, SocialSignInAdminService>();
        services.AddSingleton<IApiEndpointContributor, SocialApiEndpoints>();
        services.AddSingleton<IStorefrontEndpointContributor, SocialStorefrontEndpoints>();
        services.AddScoped<ICustomerDataContributor, SocialDataContributor>();
    }
}
