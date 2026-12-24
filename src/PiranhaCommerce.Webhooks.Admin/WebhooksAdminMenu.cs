using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Webhooks.Admin;

internal sealed class WebhooksAdminMenu : IAdminMenuContributor
{
    public IEnumerable<AdminMenuItem> GetMenuItems() =>
    [
        new("webhooks.endpoints", "Webhooks", "/admin/webhooks", Order: 93, ParentKey: "system", RequiredPermission: Permissions.WebhooksManage),
    ];
}
