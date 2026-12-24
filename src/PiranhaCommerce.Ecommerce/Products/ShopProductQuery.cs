namespace PiranhaCommerce.Ecommerce;

/// <summary>What a shopper browsing the shop asks for. All of it is optional.</summary>
public sealed class ShopProductQuery
{
    /// <summary>A category (its sub-categories count too), by id.</summary>
    public Guid? CategoryId { get; set; }

    /// <summary>A category by its slug, when the id is not known.</summary>
    public string? CategorySlug { get; set; }

    /// <summary>Words to find in the name, SKU or description (every word must appear).</summary>
    public string? Search { get; set; }

    public ShopSort Sort { get; set; }

    /// <summary>Limits are on the product's regular price, before any sale or group price.</summary>
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }

    /// <summary>Only products that can be bought now.</summary>
    public bool InStockOnly { get; set; }

    /// <summary>Brands by slug (a brand with no slug by id). A product matches when it carries any of them. Names that match no brand are ignored, and when none match, nothing does.</summary>
    public List<string> Brands { get; set; } = [];

    /// <summary>
    /// Specification values as <c>attribute:value</c> slugs (<c>finish:matte</c>). Values of one attribute are alternatives (any of them); different attributes all apply.
    /// An attribute that is unknown or not filterable is ignored. Values that match none of a known attribute's values make nothing match.
    /// </summary>
    public List<string> Specs { get; set; } = [];

    /// <summary>Tags by slug. A product matches when it has any of them. Slugs that match no tag are ignored, and when none match, nothing does.</summary>
    public List<string> Tags { get; set; } = [];

    public int? Page { get; set; }
    public int? PageSize { get; set; }

    /// <summary>The destination, for tax-inclusive prices (the shop's home country when empty).</summary>
    public string? CountryCode { get; set; }
}
