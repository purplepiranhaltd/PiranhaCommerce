using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Catalog.Admin;

internal sealed class CatalogAdminMenu : IAdminMenuContributor
{
    public IEnumerable<AdminMenuItem> GetMenuItems() =>
    [
        new("catalog", "Catalog", Icon: "box", Order: 10),
        new("catalog.products", "Products", "/admin/catalog/products", Order: 11, ParentKey: "catalog", RequiredPermission: Permissions.CatalogView),
        new("catalog.categories", "Categories", "/admin/catalog/categories", Order: 12, ParentKey: "catalog", RequiredPermission: Permissions.CatalogView),
        new("catalog.brands", "Brands", "/admin/catalog/brands", Order: 12, ParentKey: "catalog", RequiredPermission: Permissions.CatalogView),
        new("catalog.specifications", "Specifications", "/admin/catalog/specifications", Order: 12, ParentKey: "catalog", RequiredPermission: Permissions.CatalogView),
        new("catalog.tags", "Tags", "/admin/catalog/tags", Order: 12, ParentKey: "catalog", RequiredPermission: Permissions.CatalogView),
        new("reports.negative-stock", "Negative stock", "/admin/catalog/negative-stock", Order: 32, ParentKey: "reports", RequiredPermission: Permissions.CatalogView),
        new("reports.low-stock", "Low stock", "/admin/catalog/low-stock", Order: 31, ParentKey: "reports", RequiredPermission: Permissions.CatalogView),
        new("business", "Business", Icon: "home", Order: 50),
        new("business.locations", "Locations", "/admin/business/locations", Order: 51, ParentKey: "business", RequiredPermission: Permissions.CatalogView),
        new("inventory", "Inventory", Icon: "box", Order: 12),
        new("inventory.stock-transfers", "Stock transfers", "/admin/inventory/stock-transfers", Order: 13, ParentKey: "inventory", BadgeKey: "stock-transfers", RequiredPermission: Permissions.CatalogView),
        new("catalog.import-export", "Import and export", "/admin/catalog/import-export", Order: 17, ParentKey: "catalog", RequiredPermission: Permissions.CatalogView),
    ];
}
