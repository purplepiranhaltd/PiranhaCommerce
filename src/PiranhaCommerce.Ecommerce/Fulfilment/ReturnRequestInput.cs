using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace PiranhaCommerce.Ecommerce;

public sealed class ReturnRequestInput : IValidatableObject
{
    [Required, StringLength(200, MinimumLength = 1)] public string Reason { get; set; } = "";
    [StringLength(1000)] public string? Note { get; set; }
    public List<ReturnRequestLineInput> Lines { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Lines is null || Lines.Count == 0) yield return new ValidationResult("Choose at least one item to send back.", [nameof(Lines)]);
        else if (Lines.Count > 200) yield return new ValidationResult("Too many items.", [nameof(Lines)]);
        else if (Lines.Any(l => l is null || l.Quantity < 1 || l.Quantity > OrderLineQuantity.Max))
            yield return new ValidationResult($"Each quantity must be between 1 and {OrderLineQuantity.Max}.", [nameof(Lines)]);
    }
}
