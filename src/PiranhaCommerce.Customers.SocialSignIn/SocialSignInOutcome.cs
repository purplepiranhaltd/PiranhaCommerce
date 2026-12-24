namespace PiranhaCommerce.Customers.SocialSignIn;

/// <param name="SignIn">For <see cref="SocialOutcome.SignedIn"/> and the two-factor outcomes: who, and the setup token when one is needed.</param>
/// <param name="Linked">For a successful link.</param>
/// <param name="Message">A sentence a shopper can be shown, for the outcomes that have one.</param>
/// <param name="Unchanged">For a link: that account was already linked to this customer, so nothing was added.</param>
public sealed record SocialSignInOutcome(SocialOutcome Outcome, SignInResult? SignIn = null, string? Message = null, LinkedIdentityDto? Linked = null, bool Unchanged = false);
