using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Core.Plugins;

namespace PiranhaCommerce.Customers.Admin;

/// <summary>Admin pages for customers, plus the address book panel on the customer page.</summary>
public sealed class CustomersAdminPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Customers.Admin", "Customers Admin", "0.1.0", "Admin pages for customers.");

    public IReadOnlyList<IPiranhaCommercePlugin> Requires { get; } = [new CustomersPlugin()];

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton(new AdminPageAssembly(typeof(CustomersAdminPlugin).Assembly));
        services.AddSingleton<IAdminMenuContributor, CustomersAdminMenu>();
        services.AddSingleton<IAdminSlotContributor, CustomersSlotItems>();
    }
}
