namespace PiranhaCommerce.Customers.SocialSignIn;

/// <summary>What a shop does when a shopper signs in with a social account that is not linked to anyone yet, but whose email address belongs to an existing customer.</summary>
public enum SocialAccountMatching
{
    /// <summary>
    /// Never join them up on the strength of an email address. The shopper signs in the usual way and adds the social account from their
    /// profile. The safest choice, and the default: a compromised social account can reach only the accounts it was deliberately linked to.
    /// </summary>
    Never = 0,

    /// <summary>
    /// Link them when the provider says the address is verified. Convenient, and it means trusting the provider with that address:
    /// anyone who controls the social account can reach the shop account. A password set by someone who registered the address
    /// without proving it is wiped, and their sessions end, when the real owner arrives this way.
    /// </summary>
    LinkVerifiedEmail = 1,
}
