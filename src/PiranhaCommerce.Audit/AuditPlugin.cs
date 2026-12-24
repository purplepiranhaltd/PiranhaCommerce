using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Plugins;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Audit;

/// <summary>
/// An audit log of who created, changed or deleted what. Every entity class marked <see cref="AuditedAttribute"/> (products, categories, orders, prices,
/// promotions, tax, shipping and so on) is recorded in the same transaction as the change, with the signed-in user. Install it by adding this plugin.
/// </summary>
public sealed class AuditPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Audit", "Audit log", "0.1.0", "Who changed what, and when.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IModelContributor, AuditModelContributor>();
        services.AddScoped<AuditActor>();
        services.AddScoped<ISaveChangesInterceptor, AuditInterceptor>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IAuditTrail, AuditTrail>();
        services.AddSingleton<IApiEndpointContributor, AuditApiEndpoints>();
    }
}
