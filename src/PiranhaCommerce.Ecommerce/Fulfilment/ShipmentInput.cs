using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace PiranhaCommerce.Ecommerce;

public sealed class ShipmentInput : IValidatableObject
{
    /// <summary>The lines in this parcel. Leave out (or empty) to send everything not yet sent.</summary>
    public List<FulfilmentLineInput>? Lines { get; set; }

    /// <summary>
    /// Where the parcel is sent from. Needed when the lines named were taken from more than one location. Left out with no lines, an order
    /// split between locations is recorded as one parcel from each.
    /// </summary>
    public Guid? LocationId { get; set; }

    /// <summary>One of the shop's carriers (<c>/configuration/shipping-carriers</c>): its name is used as the carrier, and the tracking link is built from its template and the tracking number unless <see cref="TrackingUrl"/> is given.</summary>
    public Guid? CarrierId { get; set; }

    [StringLength(100)] public string? Carrier { get; set; }
    [StringLength(100)] public string? TrackingNumber { get; set; }
    [StringLength(500)] public string? TrackingUrl { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(TrackingUrl)
            && !(Uri.TryCreate(TrackingUrl.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)))
            yield return new ValidationResult("The tracking link must be a web address starting with http:// or https://.", [nameof(TrackingUrl)]);
        if (Lines is { Count: > 200 })
            yield return new ValidationResult("Too many lines.", [nameof(Lines)]);
        else if (Lines is not null && Lines.Any(l => l is null || l.Quantity < 1 || l.Quantity > OrderLineQuantity.Max))
            yield return new ValidationResult($"Each quantity must be between 1 and {OrderLineQuantity.Max}.", [nameof(Lines)]); // nested lines are not checked by their own attributes, and a negative one would un-send goods
    }
}
