namespace PiranhaCommerce.Ecommerce;

public sealed class ProductListingInput
{
    public bool Published { get; set; }

    /// <summary>Empty means the default class. A PUT replaces the whole listing, so leaving it out clears a class set earlier.</summary>
    public Guid? TaxClassId { get; set; }

    /// <summary>Weight in grams (shipping rates by weight add these up). Also replaced by a PUT: leaving it out clears it.</summary>
    [System.ComponentModel.DataAnnotations.Range(0, 100_000_000)]
    public int? WeightGrams { get; set; }

    /// <summary>The fewest a shopper can buy at once, from 1. Empty for no minimum. Also replaced by a PUT.</summary>
    [System.ComponentModel.DataAnnotations.Range(1, 1_000_000)]
    public int? MinOrderQuantity { get; set; }

    /// <summary>The most a shopper can buy at once, from 1 and not below the minimum. Empty for no maximum.</summary>
    [System.ComponentModel.DataAnnotations.Range(1, 1_000_000)]
    public int? MaxOrderQuantity { get; set; }
}
