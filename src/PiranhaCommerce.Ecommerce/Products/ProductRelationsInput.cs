using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class ProductRelationsInput
{
    /// <summary>Products to suggest on this product's page, in order. A PUT replaces the whole list. At most 20.</summary>
    [MaxLength(20)] public List<Guid> Related { get; set; } = [];

    /// <summary>Products to suggest with this one in the basket, in order. At most 20.</summary>
    [MaxLength(20)] public List<Guid> CrossSell { get; set; } = [];
}
