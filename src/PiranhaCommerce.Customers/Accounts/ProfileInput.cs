using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Customers;

public sealed class ProfileInput
{
    [StringLength(100)] public string? FirstName { get; set; }
    [StringLength(100)] public string? LastName { get; set; }
    [StringLength(40)] public string? Phone { get; set; }
}
