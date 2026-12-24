using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Customers.SocialSignIn.Admin.Pages;

namespace PiranhaCommerce.Customers.SocialSignIn.Admin;

internal sealed class SocialSlotItems : IAdminSlotContributor
{
    public IEnumerable<AdminSlotItem> GetItems() => [new(AdminSlots.CustomerEditPanels, typeof(CustomerSocialPanel), Order: 15)];
}
