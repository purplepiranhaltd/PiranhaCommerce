using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Catalog;

public sealed class StockLocationInput
{
    [Required, StringLength(30, MinimumLength = 1)]
    [RegularExpression("^[A-Za-z0-9][A-Za-z0-9_-]*$", ErrorMessage = "Use letters, digits, '-' and '_' only.")]
    public string Code { get; set; } = "";

    [Required, StringLength(200, MinimumLength = 1)]
    public string Name { get; set; } = "";

    public bool Active { get; set; } = true;

    /// <summary>The location to put this one inside. Left out: under the root when creating, unchanged when updating.</summary>
    public Guid? ParentId { get; set; }

    /// <summary>Left out: true when creating, unchanged when updating.</summary>
    public bool? HoldsStock { get; set; }

    /// <summary>A UK postcode, which lets the shop send an order from the location nearest the buyer. Left out: unchanged when updating. Empty: cleared.</summary>
    [StringLength(10)]
    public string? Postcode { get; set; }
}
