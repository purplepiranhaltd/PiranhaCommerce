using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Plugins;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Customers;

/// <summary>Customers and address books, shared by every sales channel (Ecommerce today, EPOS later).</summary>
public sealed class CustomersPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Customers", "Customers", "0.1.0", "Customers shared by all sales channels.");

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IModelContributor, CustomersModelContributor>();
        services.AddSingleton<IApiEndpointContributor, CustomerApiEndpoints>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<ICustomerErasureService, CustomerErasureService>();
        services.AddScoped<ICustomerGroupService, CustomerGroupService>();
        services.AddSingleton<IApiEndpointContributor, CustomerGroupEndpoints>();

        services.AddOptions<CustomerAccountOptions>().BindConfiguration(CustomerAccountOptions.SectionName);
        services.AddScoped<ICustomerAccountService, CustomerAccountService>();
        services.AddScoped<ICustomerSignInAdminService>(sp => (CustomerAccountService)sp.GetRequiredService<ICustomerAccountService>());
        services.AddScoped<ICustomerRefreshService>(sp => (CustomerAccountService)sp.GetRequiredService<ICustomerAccountService>());
        services.AddScoped<ICustomerExternalAccess>(sp => (CustomerAccountService)sp.GetRequiredService<ICustomerAccountService>());
        services.AddScoped<ICustomerTwoFactorService>(sp => (CustomerAccountService)sp.GetRequiredService<ICustomerAccountService>());
        services.AddSingleton<IStorefrontEndpointContributor, CustomerStorefrontEndpoints>();
        services.AddSingleton<PiranhaCommerce.Core.Email.IEmailTemplateContributor, CustomerEmailContributor>();
    }
}
