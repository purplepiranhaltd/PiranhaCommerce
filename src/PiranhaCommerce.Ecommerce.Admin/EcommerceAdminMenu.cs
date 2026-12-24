using PiranhaCommerce.Core.Admin;
using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Ecommerce.Admin;

internal sealed class EcommerceAdminMenu : IAdminMenuContributor
{
    public IEnumerable<AdminMenuItem> GetMenuItems() =>
    [
        new("orders", "Orders", Icon: "cart", Order: 15),
        new("orders.list", "All orders", "/admin/orders", Order: 16, ParentKey: "orders", BadgeKey: "awaiting-allocation", RequiredPermission: Permissions.OrdersView),
        new("reports.orders", "Orders", "/admin/orders/reports", Order: 30, ParentKey: "reports", RequiredPermission: Permissions.ReportsView),
        new("configuration", "Configuration", Icon: "cog", Order: 80),
        new("configuration.shipping", "Shipping methods", "/admin/configuration/shipping-methods", Order: 81, ParentKey: "configuration", RequiredPermission: Permissions.Access),
        new("configuration.shippingzones", "Shipping zones", "/admin/configuration/shipping-zones", Order: 82, ParentKey: "configuration", RequiredPermission: Permissions.Access),
        new("configuration.shippingcarriers", "Shipping carriers", "/admin/configuration/shipping-carriers", Order: 83, ParentKey: "configuration", RequiredPermission: Permissions.Access),
        new("orders.supply", "Online supply", "/admin/orders/supply", Order: 17, ParentKey: "orders", RequiredPermission: Permissions.Access),
        new("orders.tax", "Tax", "/admin/orders/tax", Order: 18, ParentKey: "orders", RequiredPermission: Permissions.Access),
        new("promotions", "Promotions", Icon: "star", Order: 16),
        new("promotions.codes", "Codes", "/admin/promotions/codes", Order: 17, ParentKey: "promotions", RequiredPermission: Permissions.CatalogView),
        new("promotions.discounts", "Discounts", "/admin/promotions/discounts", Order: 18, ParentKey: "promotions", RequiredPermission: Permissions.CatalogView),
        new("promotions.sales", "Sales", "/admin/promotions/sales", Order: 19, ParentKey: "promotions", RequiredPermission: Permissions.CatalogView),
        new("promotions.group-discounts", "Group category discounts", "/admin/promotions/group-discounts", Order: 20, ParentKey: "promotions", RequiredPermission: Permissions.CatalogView),
        new("orders.reviews", "Product reviews", "/admin/orders/reviews", Order: 20, ParentKey: "orders", RequiredPermission: Permissions.CustomersView),
        new("orders.stockalerts", "Back-in-stock requests", "/admin/orders/stock-alerts", Order: 20, ParentKey: "orders", RequiredPermission: Permissions.CatalogView),
        new("orders.wishlists", "Wishlists", "/admin/orders/wishlists", Order: 20, ParentKey: "orders", RequiredPermission: Permissions.CustomersView),
        new("orders.vouchers", "Gift vouchers", "/admin/orders/vouchers", Order: 20, ParentKey: "orders", RequiredPermission: Permissions.OrdersViewEverywhere),
        new("orders.unreconciled", "Unreconciled payments", "/admin/orders/unreconciled", Order: 21, ParentKey: "orders", BadgeKey: "unreconciled", RequiredPermission: Permissions.OrdersViewEverywhere),
        new("orders.disputes", "Disputes", "/admin/orders/disputes", Order: 22, ParentKey: "orders", BadgeKey: "disputes", RequiredPermission: Permissions.OrdersViewEverywhere),
        new("orders.returns", "Return requests", "/admin/orders/return-requests", Order: 23, ParentKey: "orders", BadgeKey: "return-requests", RequiredPermission: Permissions.OrdersView),
    ];
}
