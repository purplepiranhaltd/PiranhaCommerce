using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class EcommerceOptions
{
    public const string SectionName = "PiranhaCommerce:Ecommerce";

    /// <summary>ISO 4217 code written on every order. One currency per store for now.</summary>
    [Required, RegularExpression("^[A-Za-z]{3}$")]
    public string Currency { get; set; } = "GBP";

    /// <summary>
    /// Where online orders take stock from until the shop chooses its supplying locations (Orders, then Online supply), which replaces
    /// this. The default location when empty.
    /// </summary>
    public Guid? StockLocationId { get; set; }

    /// <summary>When true an order can only move to Processing once it is fully paid. Off by default (invoice and pay-on-collection shops).</summary>
    public bool RequirePaymentBeforeProcessing { get; set; }

    /// <summary>Email the buyer a confirmation when an order is placed. Only does anything once an email plugin is registered.</summary>
    public bool SendOrderConfirmations { get; set; } = true;

    /// <summary>Email the buyer when a parcel is sent, the order is cancelled, or a refund is recorded. Same rule: only once an email plugin is registered, and never able to fail the change itself.</summary>
    public bool SendOrderUpdates { get; set; } = true;

    /// <summary>Email the reviewer the first time the shop replies to their review. Only once an email plugin is registered, and never able to fail the reply itself.</summary>
    public bool SendReviewReplies { get; set; } = true;

    /// <summary>
    /// Who is emailed when money a payment gateway confirmed could not be booked and lands on the unreconciled list (one or more addresses,
    /// separated by commas). Empty means nobody is emailed: the list and the log are then the only places it shows. Only does anything once
    /// an email plugin is registered, and can never fail the webhook.
    /// </summary>
    public string? AlertEmail { get; set; }

    /// <summary>
    /// Open baskets nobody has touched for this many days are deleted (checked-out baskets never are). 0 keeps them for ever. Baskets hold no
    /// stock, so this is only housekeeping: a shopper who comes back later simply starts a new basket.
    /// </summary>
    [Range(0, 3650)]
    public int AbandonedBasketDays { get; set; } = 60;

    /// <summary>
    /// How long, in seconds, a shipping provider may take to prepare a price (a carrier asked for its rates). A provider that takes longer is
    /// left out of the shipping options and refused at checkout, rather than holding up the buyer.
    /// </summary>
    [Range(1, 60)]
    public int ShippingQuoteTimeoutSeconds { get; set; } = 10;

    /// <summary>How long the tax provider is waited for before the quote or order is refused.</summary>
    public int TaxQuoteTimeoutSeconds { get; set; } = 10;

    /// <summary>
    /// Whether a shopper who is not signed in may place an order (<c>POST /storefront/guest/baskets/{id}/checkout</c>). When false they can still
    /// build a basket and sign in or register to check out (the basket is merged or claimed). On by default.
    /// </summary>
    public bool AllowGuestCheckout { get; set; } = true;

    /// <summary>
    /// Whether a new or changed review waits for staff to approve it before shoppers see it. On by default; when off, reviews show at once and staff can still reject or delete them.
    /// </summary>
    public bool ReviewsNeedApproval { get; set; } = true;

    /// <summary>How many photos a shopper can attach to one review. 0 switches photos off. Needs a file store (and, to strip location data and make sizes, an image processor).</summary>
    [Range(0, 20)]
    public int MaxReviewPhotos { get; set; } = 4;

    /// <summary>How often, in seconds, to look for sold-out products that can be bought again and email the shoppers waiting for them. 0 switches the check off (a host can then call IStockAlertNotifier itself).</summary>
    [Range(0, 86_400)]
    public int StockAlertPollSeconds { get; set; } = 300;

    /// <summary>
    /// Email the shop's <see cref="AlertEmail"/> address(es) when a product on sale is at or below this much on hand across every location (the same measure as the Low stock page).
    /// Empty switches it off, and so does an empty alert address. Each product is told about once per dip: it is told about again only after it has been restocked above the level.
    /// </summary>
    [Range(0, 1_000_000)]
    public decimal? LowStockAlertLevel { get; set; }

    /// <summary>How often, in seconds, to check for low stock. 0 switches the check off (a host can then call ILowStockAlerter itself).</summary>
    [Range(0, 86_400)]
    public int LowStockAlertPollSeconds { get; set; } = 900;

    /// <summary>The shop front's unsubscribe page for back-in-stock emails, with <c>{token}</c> where the secret goes. When empty the email carries only the token.</summary>
    public string? StockAlertUnsubscribeUrlTemplate { get; set; }

    /// <summary>
    /// The shop's home country (two letters, e.g. GB). Price lookups that are not told a destination show tax-inclusive prices for it. Leave empty to show
    /// no tax-inclusive prices unless the caller names a country.
    /// </summary>
    [RegularExpression("^[A-Za-z]{2}$", ErrorMessage = "Use a two-letter country code such as GB.")]
    public string? DefaultCountryCode { get; set; }

    /// <summary>
    /// Orders still at Placed with no payment at all after this many hours are cancelled, which puts their stock back for other buyers (the buyer is
    /// emailed like any cancel). 0 (the default) never does it: shops that take orders on account or by invoice, or that record payments by hand
    /// later, must leave it off. Paid or part-paid orders and orders already in progress are never touched.
    /// </summary>
    [Range(0, 8760)]
    public int UnpaidOrderHours { get; set; }
}
