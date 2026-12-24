using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Customers.Admin.Pages;

namespace PiranhaCommerce.Customers.Admin;

internal sealed class CustomersSlotItems : IAdminSlotContributor
{
    public IEnumerable<AdminSlotItem> GetItems() =>
        [new(AdminSlots.CustomerEditPanels, typeof(CustomerAddressesPanel), Order: 10), new(AdminSlots.CustomerEditPanels, typeof(CustomerGroupsPanel), Order: 20)];
}
