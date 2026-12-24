using PiranhaCommerce.Core.Admin;

namespace PiranhaCommerce.Example.Warranty;

internal sealed class WarrantySlots : IAdminSlotContributor
{
    public IEnumerable<AdminSlotItem> GetItems() => [new(AdminSlots.ProductEditPanels, typeof(WarrantyPanel), Order: 20)];
}
