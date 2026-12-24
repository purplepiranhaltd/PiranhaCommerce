using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Customers;

public sealed class CustomerInput
{
    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = "";

    [StringLength(100)] public string? FirstName { get; set; }
    [StringLength(100)] public string? LastName { get; set; }
    [StringLength(40)] public string? Phone { get; set; }
    [StringLength(2000)] public string? Notes { get; set; }
    public bool Active { get; set; } = true;
}
