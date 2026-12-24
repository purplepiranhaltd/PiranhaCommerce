namespace PiranhaCommerce.Customers;

/// <summary>
/// What a package needs to sign shoppers in by some means other than a password, while keeping every rule that already protects them:
/// switched-off customers, lockout, two-factor and the verified-email rule all still apply. The package proves WHO the shopper is
/// (it is the one that trusts a provider); this decides whether they may come in and hands back what the token endpoint needs.
/// </summary>
public interface ICustomerExternalAccess
{
    /// <summary>The customer with this address, or null.</summary>
    Task<ExistingCustomer?> FindByEmailAsync(string email, CancellationToken ct = default);

    /// <summary>
    /// Makes a customer with no password the shopper knows (a random one nobody is told, so password sign-in is closed until they choose one
    /// with "forgot password"). Conflict when the address is already a customer. <paramref name="emailVerified"/> records that the provider vouched for it.
    /// </summary>
    Task<ProfileDto> CreateAsync(string email, string? firstName, string? lastName, bool emailVerified, CancellationToken ct = default);

    /// <summary>
    /// The provider has vouched for this address and the shop has chosen to trust that: makes the sign-in belong to the person who holds the
    /// address. A password set by whoever registered it first is wiped (they may have been a stranger who got there first), every live
    /// session ends, and the address counts as verified. Makes the sign-in if the customer had none.
    /// </summary>
    Task AdoptAsync(Guid customerId, CancellationToken ct = default);

    /// <summary>
    /// The shopper has proved who they are some other way. Applies the rest: the customer must be active and not locked out, then
    /// two-factor (a code is asked for, or setup is when the shop requires it). <paramref name="code"/> is the app or recovery code.
    /// </summary>
    Task<SignInResult> SignInAsync(Guid customerId, string? code, CancellationToken ct = default);

    /// <summary>Adds a line to the customer's sign-in history, with no actor (it was the shopper).</summary>
    Task RecordAsync(Guid customerId, string action, string? detail, CancellationToken ct = default);

    /// <summary>Adds a line to the customer's sign-in history for something a member of staff did.</summary>
    Task RecordByStaffAsync(Guid customerId, string action, string? actor, string? detail, CancellationToken ct = default);
}
