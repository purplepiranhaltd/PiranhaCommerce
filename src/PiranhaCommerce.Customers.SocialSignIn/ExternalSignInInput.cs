using System.ComponentModel.DataAnnotations;

namespace PiranhaCommerce.Customers.SocialSignIn;

public sealed class ExternalSignInInput
{
    /// <summary>The ID token the provider's sign-in gave the app.</summary>
    [Required, StringLength(8192)]
    public string IdToken { get; set; } = "";

    /// <summary>The nonce the app asked the provider to put in the token, if it used one. Checked when sent.</summary>
    [StringLength(200)]
    public string? Nonce { get; set; }

    /// <summary>The shop's two-factor code (authenticator app or recovery code), when the shopper has one set up and has just been asked for it.</summary>
    [StringLength(32)]
    public string? Code { get; set; }
}
