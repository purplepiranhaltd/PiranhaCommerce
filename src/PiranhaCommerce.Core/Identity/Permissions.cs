namespace PiranhaCommerce.Core.Identity;

/// <summary>The permissions the built-in packages define.</summary>
public static class Permissions
{
    public const string CatalogView = "catalog.view";
    public const string CatalogEdit = "catalog.edit";
    public const string PricesManage = "prices.manage";
    public const string StockAdjust = "stock.adjust";
    public const string StockTransfer = "stock.transfer";
    public const string OrdersView = "orders.view";
    public const string OrdersCreate = "orders.create";
    public const string OrdersFulfil = "orders.fulfil";
    public const string OrdersRefund = "orders.refund";
    public const string VouchersManage = "vouchers.manage";
    public const string CustomersView = "customers.view";
    public const string CustomersManage = "customers.manage";
    public const string ReviewsModerate = "reviews.moderate";
    public const string SettingsManage = "settings.manage";
    public const string ReportsView = "reports.view";
    public const string AuditView = "audit.view";
    public const string WebhooksManage = "webhooks.manage";
    public const string StaffManage = "staff.manage";

    /// <summary>Not assignable: held by someone who manages staff for the whole business, not just a location. Needed for roles and API keys.</summary>
    public const string StaffManageEverywhere = "staff.manage.everywhere";

    /// <summary>Not assignable: orders.view held at every location, so the whole business's orders, baskets, vouchers, disputes and payments may be seen.</summary>
    public const string OrdersViewEverywhere = "orders.view.everywhere";

    /// <summary>Not assignable: orders.fulfil held at every location. Needed for what is about a whole order or its money: cancelling, taking payment, return requests.</summary>
    public const string OrdersFulfilEverywhere = "orders.fulfil.everywhere";

    /// <summary>Not assignable: orders.refund together with orders.view at every location. Refunding is a whole-business matter.</summary>
    public const string OrdersRefundEverywhere = "orders.refund.everywhere";

    /// <summary>Not assignable: held by anyone who has at least one permission, and by administrators. Lets a person into the admin.</summary>
    public const string Access = "access";

    /// <summary>Not assignable: held by administrators only. The default for an endpoint or page that does not name a permission.</summary>
    public const string Administrator = "administrator";

    /// <summary>Not assignable: held by any active person who is signed in, even one with no role or who has yet to set up two-factor sign-in.</summary>
    public const string SignedIn = "signedin";
}
