using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Core.Plugins;

namespace PiranhaCommerce.Email.Outbox.Admin;

/// <summary>The failed emails page (Email > Failed emails). Adds the outbox itself, so add this plugin after your email plugin.</summary>
public sealed class EmailOutboxAdminPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Email.Outbox.Admin", "Email outbox Admin", "0.1.0", "Failed emails, with a button to send one again.");

    public IReadOnlyList<IPiranhaCommercePlugin> Requires { get; } = [new EmailOutboxPlugin()];

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton(new AdminPageAssembly(typeof(EmailOutboxAdminPlugin).Assembly));
        services.AddSingleton<IAdminMenuContributor, EmailOutboxAdminMenu>();
    }
}

internal sealed class EmailOutboxAdminMenu : IAdminMenuContributor
{
    public IEnumerable<AdminMenuItem> GetMenuItems() =>
    [
        new("email", "Email", Icon: "mail", Order: 40),
        new("email.failed", "Failed emails", "/admin/email/failed", Order: 42, ParentKey: "email", RequiredPermission: Permissions.SettingsManage),
    ];
}
