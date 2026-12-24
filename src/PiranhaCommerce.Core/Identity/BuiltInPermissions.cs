namespace PiranhaCommerce.Core.Identity;

/// <summary>The built-in permissions, so every package can name them without each defining its own.</summary>
internal sealed class BuiltInPermissions : IPermissionContributor
{
    public IEnumerable<Permission> GetPermissions() =>
    [
        new(Permissions.CatalogView, "View the catalogue", "Catalogue", "See products, categories, brands, specifications, tags, stock and the catalogue export."),
        new(Permissions.CatalogEdit, "Edit the catalogue", "Catalogue", "Create, change and delete products, categories, brands, pictures and variants, and import products.", [Permissions.CatalogView]),
        new(Permissions.PricesManage, "Manage prices and promotions", "Catalogue", "Change prices, quantity breaks, group prices, sales, promotions and discounts.", [Permissions.CatalogView]),
        new(Permissions.StockAdjust, "Adjust stock", "Stock", "Add or remove stock, record counts, and manage stock locations.", [Permissions.CatalogView], PerLocation: true),
        new(Permissions.StockTransfer, "Move stock between locations", "Stock", "Raise, send and receive stock transfers.", [Permissions.CatalogView], PerLocation: true),
        new(Permissions.OrdersView, "View orders", "Orders", "See orders. Given at a location, only the orders that location supplies; held for the whole business, also baskets, vouchers, disputes, return requests and unreconciled payments.", PerLocation: true),
        new(Permissions.OrdersCreate, "Create orders", "Orders", "Start baskets and place orders for customers, such as phone orders and tills.", [Permissions.OrdersView]),
        new(Permissions.OrdersFulfil, "Fulfil orders", "Orders", "Move orders on, ship parcels and handle returns. Given at a location, only for the items that location supplies; held for the whole business, also cancelling, taking payments and answering return requests.", [Permissions.OrdersView], PerLocation: true),
        new(Permissions.OrdersRefund, "Refund money", "Orders", "Refund payments, resolve disputes and book unreconciled payments. Always for the whole business.", [Permissions.OrdersView]),
        new(Permissions.VouchersManage, "Manage gift vouchers", "Orders", "Issue, adjust and cancel gift vouchers.", [Permissions.OrdersView]),
        new(Permissions.CustomersView, "View customers", "Customers", "See customers, their addresses and groups. Includes personal details."),
        new(Permissions.CustomersManage, "Manage customers", "Customers", "Change customers and groups, end sessions, and export or erase a customer's data.", [Permissions.CustomersView]),
        new(Permissions.ReviewsModerate, "Moderate reviews", "Customers", "Approve, reject and reply to reviews and their photos.", [Permissions.CustomersView]),
        new(Permissions.SettingsManage, "Change shop settings", "Settings", "Shipping zones, carriers and methods, tax rules and classes, and email wording."),
        new(Permissions.ReportsView, "View reports", "Reporting", "Sales, product, customer and tax reports."),
        new(Permissions.AuditView, "View the audit log", "Reporting", "See who changed what, and when."),
        new(Permissions.WebhooksManage, "Manage webhooks", "Settings", "Create and change webhook endpoints and see their deliveries."),
        new(Permissions.StaffManage, "Manage staff and roles", "Staff", "Add and change staff and give them roles. Given at a location, only for the people there; held for the whole business, also roles and API keys.", PerLocation: true),
    ];
}
