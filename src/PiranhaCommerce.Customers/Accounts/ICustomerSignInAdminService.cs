using PiranhaCommerce.Core.Identity;

namespace PiranhaCommerce.Customers;

/// <summary>What staff can do about a shopper's sign-in. Every method says false/null when the customer (or their sign-in) does not exist.</summary>
public interface ICustomerSignInAdminService
{
    Task<CustomerSignInDto?> GetAsync(Guid customerId, CancellationToken ct = default);

    /// <summary>The state of many customers at once (one query), for a list. Customers that do not exist are left out.</summary>
    Task<IReadOnlyDictionary<Guid, SignInState>> GetStatesAsync(IReadOnlyCollection<Guid> customerIds, CancellationToken ct = default);

    /// <summary>Clears a lockout and the count of wrong passwords. False when there is no sign-in.</summary>
    [RequiresPermission(Permissions.CustomersManage)]
    Task<bool> UnlockAsync(Guid customerId, string? actor = null, CancellationToken ct = default);

    /// <summary>Ends every live session at once (a token is refused on its next call). They can sign in again. False when there is no sign-in.</summary>
    [RequiresPermission(Permissions.CustomersManage)]
    Task<bool> SignOutEverywhereAsync(Guid customerId, string? actor = null, CancellationToken ct = default);

    /// <summary>
    /// Emails them a link to choose a password. For a customer with no sign-in this is the invitation: following the link creates it,
    /// the email address being the proof. Null when the customer does not exist.
    /// </summary>
    [RequiresPermission(Permissions.CustomersManage)]
    Task<ResetLinkOutcome?> SendResetLinkAsync(Guid customerId, string? actor = null, CancellationToken ct = default);

    /// <summary>
    /// Deletes the sign-in (the customer, their addresses and orders stay) and spends any link already emailed, so an old one cannot bring
    /// it back. They can still ask for a new link themselves. False when there was none.
    /// </summary>
    [RequiresPermission(Permissions.CustomersManage)]
    Task<bool> RemoveAsync(Guid customerId, string? actor = null, CancellationToken ct = default);

    /// <summary>
    /// Turns off the shopper's two-factor sign-in and forgets its key and recovery codes, for a shopper who has lost their phone and their recovery
    /// codes. Staff must be sure who they are talking to first. They can set it up again. False when it was not on.
    /// </summary>
    [RequiresPermission(Permissions.CustomersManage)]
    Task<bool> ResetTwoFactorAsync(Guid customerId, string? actor = null, CancellationToken ct = default);

    /// <summary>Staff vouch for the address (they checked it another way). False when there is no sign-in.</summary>
    [RequiresPermission(Permissions.CustomersManage)]
    Task<bool> MarkEmailVerifiedAsync(Guid customerId, string? actor = null, CancellationToken ct = default);

    /// <summary>What staff have done about this customer's sign-in, newest first (at most <paramref name="limit"/>, default 50). Null when the customer does not exist.</summary>
    Task<IReadOnlyList<SignInEventDto>?> HistoryAsync(Guid customerId, int limit = 50, CancellationToken ct = default);
}
