using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Customers;

public sealed class AddressInput
{
    [StringLength(100)] public string? Label { get; set; }
    [StringLength(200)] public string? Recipient { get; set; }
    [Required, StringLength(200)] public string Line1 { get; set; } = "";
    [StringLength(200)] public string? Line2 { get; set; }
    [Required, StringLength(100)] public string City { get; set; } = "";
    [StringLength(100)] public string? Region { get; set; }
    [StringLength(20)] public string? PostalCode { get; set; }

    [Required, RegularExpression("^[A-Za-z]{2}$", ErrorMessage = "Use a two-letter country code such as GB.")]
    public string CountryCode { get; set; } = "";
}
