using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Audit.Admin;

internal sealed class AuditAdminMenu : IAdminMenuContributor
{
    public IEnumerable<AdminMenuItem> GetMenuItems() =>
    [
        new("audit.log", "Audit log", "/admin/audit", Order: 94, ParentKey: "system", RequiredPermission: Permissions.AuditView),
    ];
}
