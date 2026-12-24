using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Customers.SocialSignIn;

public sealed class ExternalLinkInput
{
    [Required, StringLength(8192)]
    public string IdToken { get; set; } = "";

    [StringLength(200)]
    public string? Nonce { get; set; }
}
