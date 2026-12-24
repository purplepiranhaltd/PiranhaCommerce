namespace PiranhaCommerce.Ecommerce;

/// <summary>Owned by the order (columns on the order row). A copy: it is never linked to the customer's address book.</summary>
public class OrderAddress
{
    public string? Recipient { get; set; }
    public required string Line1 { get; set; }
    public string? Line2 { get; set; }
    public required string City { get; set; }
    public string? Region { get; set; }
    public string? PostalCode { get; set; }
    public required string CountryCode { get; set; }
}
