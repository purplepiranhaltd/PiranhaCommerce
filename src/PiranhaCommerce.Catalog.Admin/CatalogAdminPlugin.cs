using Microsoft.Extensions.DependencyInjection;
using PiranhaCommerce.Catalog.Admin.Pages;
using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Core.Plugins;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Catalog.Admin;

/// <summary>Admin pages for the shared catalogue. Reference example of a plugin contributing admin pages.</summary>
public sealed class CatalogAdminPlugin : IPiranhaCommercePlugin
{
    public PluginInfo Info { get; } = new("PiranhaCommerce.Catalog.Admin", "Catalog Admin", "0.1.0", "Admin pages for products.");

    public IReadOnlyList<IPiranhaCommercePlugin> Requires { get; } = [new CatalogPlugin()];

    public void ConfigureServices(IServiceCollection services)
    {
        // Lets the admin router and endpoint mapping find this assembly's @page components.
        services.AddSingleton(new AdminPageAssembly(typeof(CatalogAdminPlugin).Assembly));
        services.AddSingleton<IAdminMenuContributor, CatalogAdminMenu>();
        services.AddSingleton<IAdminSlotContributor, CatalogSlotItems>();
        services.AddSingleton<IAdminBadgeProvider, StockTransfersBadge>();
    }
}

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

/// <summary>The number of transfers still in transit, shown beside the menu entry.</summary>
internal sealed class StockTransfersBadge : IAdminBadgeProvider
{
    public string Key => "stock-transfers";
    public Task<int> CountAsync(IServiceProvider services, CancellationToken ct = default) => services.GetRequiredService<IStockTransferService>().InTransitCountAsync(ct);
}
