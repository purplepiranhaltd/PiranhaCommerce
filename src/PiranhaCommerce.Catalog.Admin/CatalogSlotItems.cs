using PiranhaCommerce.Catalog.Admin.Pages;
using PiranhaCommerce.Core.Admin;

namespace PiranhaCommerce.Catalog.Admin;

internal sealed class CatalogSlotItems : IAdminSlotContributor
{
    public IEnumerable<AdminSlotItem> GetItems() =>
        [
            new(AdminSlots.ProductEditPanels, typeof(ProductImagesPanel), Order: 3),
            new(AdminSlots.ProductEditPanels, typeof(ProductVariantsPanel), Order: 4),
            new(AdminSlots.ProductEditPanels, typeof(ProductCategoriesPanel), Order: 5),
            new(AdminSlots.ProductEditPanels, typeof(ProductBrandPanel), Order: 5),
            new(AdminSlots.ProductEditPanels, typeof(ProductSpecsPanel), Order: 5),
            new(AdminSlots.ProductEditPanels, typeof(ProductTagsPanel), Order: 5),
            new(AdminSlots.ProductEditPanels, typeof(ProductBarcodesPanel), Order: 6),
            new(AdminSlots.ProductEditPanels, typeof(ProductStockPanel), Order: 7),
            new(AdminSlots.StaffPersonPanels, typeof(StaffLocationsPanel), Order: 1),
        ];
}
