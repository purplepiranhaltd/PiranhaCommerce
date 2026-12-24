using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Email.Smtp.Admin;

internal sealed class SmtpEmailAdminMenu : IAdminMenuContributor
{
    public IEnumerable<AdminMenuItem> GetMenuItems() =>
    [
        new("email", "Email", Icon: "mail", Order: 40),
        new("email.templates", "Email templates", "/admin/email/templates", Order: 41, ParentKey: "email", RequiredPermission: Permissions.Access),
    ];
}
