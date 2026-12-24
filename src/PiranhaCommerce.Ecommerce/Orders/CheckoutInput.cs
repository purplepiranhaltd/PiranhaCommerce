using System.ComponentModel.DataAnnotations;
using PiranhaCommerce.Customers;

namespace PiranhaCommerce.Ecommerce;

public sealed class CheckoutInput
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    /// <summary>Optional link to a customer record. Must exist when given.</summary>
    public Guid? CustomerId { get; set; }

    [Required]
    public AddressInput? ShippingAddress { get; set; }

    /// <summary>Required whenever the store has any active shipping method.</summary>
    public Guid? ShippingMethodId { get; set; }

    /// <summary>Defaults to the shipping address.</summary>
    public AddressInput? BillingAddress { get; set; }

    [StringLength(2000)]
    public string? Notes { get; set; }
}
