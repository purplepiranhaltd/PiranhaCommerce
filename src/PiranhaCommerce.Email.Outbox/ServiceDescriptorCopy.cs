using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Email;

namespace PiranhaCommerce.Email.Outbox;

internal static class ServiceDescriptorCopy
{
    /// <summary>Registers the same implementation again under a key, so the original can still be reached once <see cref="IEmailSender"/> is replaced.</summary>
    public static void AddKeyed(this IServiceCollection services, ServiceDescriptor d, string key)
    {
        if (d.ImplementationInstance is { } instance) services.Add(new ServiceDescriptor(typeof(IEmailSender), key, instance));
        else if (d.ImplementationFactory is { } factory) services.Add(new ServiceDescriptor(typeof(IEmailSender), key, (sp, _) => factory(sp), d.Lifetime));
        else services.Add(new ServiceDescriptor(typeof(IEmailSender), key, d.ImplementationType!, d.Lifetime));
    }
}
