namespace PiranhaCommerce.Customers;

/// <summary>Unverified is only ever returned for a CORRECT password, so it tells nobody that an address has an account.</summary>
public enum SignInStatus
{
    Valid, Invalid, LockedOut, Unverified,
    /// <summary>The password is right and two-factor is on: ask for the code. Only said for a correct password.</summary>
    TwoFactorRequired,
    /// <summary>The password is right, the shop requires two-factor and this shopper has not set it up: <see cref="SignInResult.SetupToken"/> lets them.</summary>
    TwoFactorSetupRequired,
}
