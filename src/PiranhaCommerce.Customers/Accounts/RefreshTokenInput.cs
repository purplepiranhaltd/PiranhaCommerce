namespace PiranhaCommerce.Customers;

public sealed class RefreshTokenInput
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(200)]
    public string RefreshToken { get; set; } = "";
}
