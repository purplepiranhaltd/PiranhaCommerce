using PiranhaCommerce.Admin.Services;
using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Admin;

/// <summary>The admin's own menu entries: the pages that belong to the admin itself, not to a package.</summary>
internal sealed class AdminCoreMenu : IAdminMenuContributor
{
    public IEnumerable<AdminMenuItem> GetMenuItems() =>
    [
        new("staff", "Staff", Icon: "users", Order: 85),
        new("staff.people", "People", "/admin/staff", Order: 86, ParentKey: "staff", RequiredPermission: Permissions.StaffManage),
        new("staff.roles", "Roles", "/admin/staff/roles", Order: 87, ParentKey: "staff", RequiredPermission: Permissions.StaffManageEverywhere),
        new(AdminMenuService.SystemKey, "System", Icon: "cog", Order: 90),
        new("system.plugins", "Plugins", "/admin/system/plugins", Order: 91, ParentKey: AdminMenuService.SystemKey, RequiredPermission: Permissions.SettingsManage),
        new("system.apikeys", "API keys", "/admin/staff/api-keys", Order: 92, ParentKey: AdminMenuService.SystemKey, RequiredPermission: Permissions.StaffManageEverywhere),
    ];
}
