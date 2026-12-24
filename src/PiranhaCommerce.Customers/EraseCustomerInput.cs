using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Customers;

public sealed class EraseCustomerInput
{
    /// <summary>The customer's email address, typed to confirm. A mistyped id can then never erase the wrong person.</summary>
    [Required, StringLength(256)]
    public string ConfirmEmail { get; set; } = "";
}
