using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class GroupCategoryDiscountInput
{
    /// <summary>0 to 100, up to 2 decimal places. 0 means no discount in this category even if the group has a percentage overall.</summary>
    [Range(typeof(decimal), "0", "100")] public decimal Percent { get; set; }
}
