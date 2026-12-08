using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Core.Plugins;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Audit.Admin;

/// <summary>The audit log page (System > Audit log).</summary>
public sealed class AuditAdminPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Audit.Admin", "Audit log Admin", "0.1.0", "Admin page for the audit log.");

    public IReadOnlyList<IPiranhaCommercePlugin> Requires { get; } = [new AuditPlugin()];

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton(new AdminPageAssembly(typeof(AuditAdminPlugin).Assembly));
        services.AddSingleton<IAdminMenuContributor, AuditAdminMenu>();
    }
}

internal sealed class AuditAdminMenu : IAdminMenuContributor
{
    public IEnumerable<AdminMenuItem> GetMenuItems() =>
    [
        new("audit.log", "Audit log", "/admin/audit", Order: 94, ParentKey: "system", RequiredPermission: Permissions.AuditView),
    ];
}
