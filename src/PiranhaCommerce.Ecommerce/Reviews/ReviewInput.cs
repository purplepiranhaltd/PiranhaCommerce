using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class ReviewInput
{
    /// <summary>The product, or one of its variants (the review is kept against the parent).</summary>
    public Guid ProductId { get; set; }

    [Range(1, 5)] public int Rating { get; set; }
    [StringLength(100)] public string? Title { get; set; }
    [StringLength(4000)] public string? Body { get; set; }

    /// <summary>The name shown with the review. Left empty it is the first name and the first letter of the last name, or "A customer". Never the email address.</summary>
    [StringLength(50)] public string? DisplayName { get; set; }
}
