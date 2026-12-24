namespace PiranhaCommerce.Customers;

/// <summary>An existing customer found by email address, for a package that signs shoppers in some other way (social sign-in).</summary>
/// <param name="HasSignIn">They have a login (a password, or a placeholder made for a social account).</param>
/// <param name="EmailVerified">They have proved the address, so a stranger cannot have registered it first.</param>
public sealed record ExistingCustomer(Guid Id, bool HasSignIn, bool EmailVerified);
