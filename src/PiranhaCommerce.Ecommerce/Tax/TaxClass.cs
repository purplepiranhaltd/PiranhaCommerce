using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A kind of goods taxed alike (Standard, Reduced, Zero ...). Each product has one (the default class when none is chosen), and the
/// shop's <see cref="ITaxProvider"/> decides what each class is charged, so the same country can charge different rates on different goods.
/// </summary>
[Audited]
public class TaxClass : AuditableEntity
{
    public required string Name { get; set; }

    /// <summary>The class of products with none chosen, and of shipping. Exactly one class is the default.</summary>
    public bool IsDefault { get; set; }
}
