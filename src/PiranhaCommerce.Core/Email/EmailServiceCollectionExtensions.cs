using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace PiranhaCommerce.Core.Email;

public static class EmailServiceCollectionExtensions
{
    /// <summary>Registers the do-nothing default unless a real sender is already registered, and the template catalog. Safe to call more than once.</summary>
    public static IServiceCollection AddPiranhaCommerceEmailDefaults(this IServiceCollection services)
    {
        services.TryAddSingleton<IEmailSender, NoEmailSender>();
        services.TryAddSingleton<IEmailTemplateCatalog, EmailTemplateCatalog>();
        return services;
    }
}
