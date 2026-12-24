using PiranhaCommerce.Core.Domain;
using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Catalog;

/// <summary>A scannable code for a product. A product can have several; a code identifies at most one product.</summary>
[Audited]
public class ProductBarcode : Entity
{
    public Guid ProductId { get; set; }

    /// <summary>The code as entered (trimmed).</summary>
    public required string Code { get; set; }

    /// <summary>Canonical form used for matching and uniqueness; see <see cref="BarcodeNormalizer"/>.</summary>
    public required string NormalizedCode { get; set; }
}
