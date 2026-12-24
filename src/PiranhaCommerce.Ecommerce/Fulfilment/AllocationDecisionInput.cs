using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace PiranhaCommerce.Ecommerce;

public sealed class AllocationDecisionInput : IValidatableObject
{
    /// <summary>
    /// Where each line's unsent items are to come from. The shares given for a line must add up to what is left to send; a line not listed
    /// stays as it is. Leave out altogether to confirm what is already set aside.
    /// </summary>
    public List<AllocationShareInput>? Shares { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Shares is { Count: > 1000 }) yield return new ValidationResult("Too many shares.", [nameof(Shares)]);
        else if (Shares is not null && Shares.Any(s => s is null || s.Quantity < 0 || s.Quantity > OrderLineQuantity.Max))
            yield return new ValidationResult($"Each quantity must be between 0 and {OrderLineQuantity.Max}.", [nameof(Shares)]);
        else if (Shares is not null && Shares.Select(s => (s.OrderLineId, s.LocationId)).Distinct().Count() != Shares.Count)
            yield return new ValidationResult("List each item once for each location.", [nameof(Shares)]);
    }
}
