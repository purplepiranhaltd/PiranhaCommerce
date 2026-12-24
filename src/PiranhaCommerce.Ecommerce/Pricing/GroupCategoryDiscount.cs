using PiranhaCommerce.Core.Audit;

namespace PiranhaCommerce.Ecommerce;

/// <summary>A percentage off, for the members of one group, on every product in a category (and its sub-categories). Overrides the group's own percentage there.</summary>
[Audited]
public class GroupCategoryDiscount
{
    public Guid GroupId { get; set; }
    public Guid CategoryId { get; set; }
    public decimal Percent { get; set; }
}
