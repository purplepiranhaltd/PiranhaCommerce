using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Email.Outbox.Admin;

internal sealed class EmailOutboxAdminMenu : IAdminMenuContributor
{
    public IEnumerable<AdminMenuItem> GetMenuItems() =>
    [
        new("email", "Email", Icon: "mail", Order: 40),
        new("email.failed", "Failed emails", "/admin/email/failed", Order: 42, ParentKey: "email", RequiredPermission: Permissions.SettingsManage),
    ];
}
