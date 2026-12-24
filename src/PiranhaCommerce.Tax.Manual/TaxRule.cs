using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Tax.Manual;

/// <summary>
/// Tax charged on top of the price (prices are tax-exclusive) for one <see cref="TaxClass"/>, by the country the order ships to.
/// <see cref="CountryCode"/> "*" is the fallback for countries without a rule of their own for that class. A class with no rule
/// for the country (and no fallback) is not taxed there.
/// </summary>
[Audited]
public class TaxRule : AuditableEntity
{
    public const string Fallback = "*";

    public Guid TaxClassId { get; set; } = TaxClasses.StandardId;
    public required string CountryCode { get; set; }
    public required string Name { get; set; }
    /// <summary>Percent, e.g. 20 for 20%.</summary>
    public decimal Rate { get; set; }
}
