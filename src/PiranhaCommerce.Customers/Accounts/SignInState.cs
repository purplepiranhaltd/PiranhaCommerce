namespace PiranhaCommerce.Customers;

/// <summary>Where a customer's sign-in stands, as staff see it.</summary>
public enum SignInState
{
    /// <summary>No sign-in: a customer made by staff or by a guest order. A reset link doubles as their first invitation.</summary>
    None,
    Active,
    /// <summary>Too many wrong passwords; clears by itself at <see cref="CustomerSignInDto.LockedUntil"/>, or when staff unlock it.</summary>
    Locked,
    /// <summary>The customer record is switched off (the Active flag): every session ended and nothing signs in.</summary>
    Disabled,
}
