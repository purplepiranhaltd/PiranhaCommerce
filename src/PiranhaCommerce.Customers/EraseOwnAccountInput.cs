namespace PiranhaCommerce.Customers;

public sealed class EraseOwnAccountInput
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(128)]
    public string Password { get; set; } = "";
}
