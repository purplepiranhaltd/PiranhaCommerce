using PiranhaCommerce.Customers;

namespace PiranhaCommerce.Ecommerce;

/// <param name="ShipTo">Where the parcel is going, for a rule that cares.</param>
/// <param name="Lines">What was ordered.</param>
/// <param name="Sources">The supplying locations, most preferred first.</param>
/// <param name="Prepared">What the rule's own <see cref="IOrderAllocationRule.PrepareAsync"/> returned.</param>
public sealed record AllocationRequest(AddressInput ShipTo, IReadOnlyList<AllocationLine> Lines, IReadOnlyList<AllocationSource> Sources, object? Prepared = null);
