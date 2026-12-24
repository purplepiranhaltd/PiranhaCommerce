using PiranhaCommerce.Core.Audit;
using PiranhaCommerce.Core.Domain;

namespace PiranhaCommerce.Ecommerce;

/// <summary>
/// A promo code: a discount on the goods in a basket, taken off BEFORE shipping and tax are worked out. It never reduces shipping or
/// tax directly (tax falls only because the goods it is charged on cost less).
/// </summary>
[Audited]
public class Promotion : AuditableEntity
{
    /// <summary>Upper-case. Fixed once created: orders and usage counts refer to it.</summary>
    public required string Code { get; set; }
    public string? Name { get; set; }
    public PromotionKind Kind { get; set; }

    /// <summary>Percent (0-100) or a money amount, by <see cref="Kind"/>.</summary>
    public decimal Value { get; set; }

    /// <summary>The goods must total at least this (before the discount) for the code to apply.</summary>
    public decimal? MinSubtotal { get; set; }
    public DateTimeOffset? StartsUtc { get; set; }
    public DateTimeOffset? EndsUtc { get; set; }

    /// <summary>Most orders that may use the code. Empty means no limit.</summary>
    public int? MaxRedemptions { get; set; }
    public int Redeemed { get; set; }
    public bool Active { get; set; } = true;

    /// <summary>When set, only signed-in customers in this group can use the code. A plain value in the model with a database link (restrict).</summary>
    public Guid? CustomerGroupId { get; set; }
}
