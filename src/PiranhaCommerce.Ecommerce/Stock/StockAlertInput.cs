using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Ecommerce;

public sealed class StockAlertInput
{
    /// <summary>A simple product, or one variant of a product with options.</summary>
    public Guid ProductId { get; set; }

    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = "";
}
