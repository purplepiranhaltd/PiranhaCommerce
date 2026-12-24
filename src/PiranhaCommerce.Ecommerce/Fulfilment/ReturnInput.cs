using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace PiranhaCommerce.Ecommerce;

public sealed class ReturnInput : IValidatableObject
{
    [Required, StringLength(200, MinimumLength = 1)]
    public string Reason { get; set; } = "";

    [StringLength(1000)] public string? Note { get; set; }

    public List<ReturnLineInput> Lines { get; set; } = [];

    /// <summary>The approved buyer request these goods answer, if any. It is marked Received. Must belong to this order and be Approved.</summary>
    public Guid? ReturnRequestId { get; set; }

    /// <summary>
    /// Where the goods came back to, for those put back on the shelf. Left out, they go back where they were sent from. Naming anywhere
    /// else needs the right to adjust stock there.
    /// </summary>
    public Guid? LocationId { get; set; }

    /// <summary>Include the delivery charge in the suggested refund. Allowed once per order.</summary>
    public bool IncludeShipping { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Lines is null || Lines.Count == 0) yield return new ValidationResult("Choose at least one item that came back.", [nameof(Lines)]);
        else if (Lines.Count > 200) yield return new ValidationResult("Too many lines.", [nameof(Lines)]);
        else if (Lines.Any(l => l is null || l.Quantity < 1 || l.Quantity > OrderLineQuantity.Max))
            yield return new ValidationResult($"Each quantity must be between 1 and {OrderLineQuantity.Max}.", [nameof(Lines)]); // a negative one would un-return goods and take stock off the shelf
    }
}
