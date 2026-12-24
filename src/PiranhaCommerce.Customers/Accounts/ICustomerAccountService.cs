namespace PiranhaCommerce.Customers;

public interface ICustomerAccountService
{
    /// <summary>
    /// Creates a customer with a sign-in. Refused when the email already belongs to ANY customer (including one made by staff or by
    /// a guest order): taking over such a record would expose its order history to whoever typed the address. Linking those needs
    /// proof of email ownership, which does not exist yet.
    /// </summary>
    Task<ProfileDto> RegisterAsync(RegisterInput input, CancellationToken ct = default);

    /// <summary>One check for wrong passwords, unknown emails, customers without an account and inactive customers: all Invalid. Checks the password only.</summary>
    Task<SignInResult> CheckAsync(string email, string password, CancellationToken ct = default);

    /// <summary>
    /// The sign-in itself: the password, and then the code when two-factor is on. A wrong code counts toward the same lockout as a wrong
    /// password, and a right password alone does not clear that count, so the code cannot be guessed at leisure.
    /// </summary>
    Task<SignInResult> SignInAsync(string email, string password, string? code, CancellationToken ct = default);

    /// <summary>Null when the customer is missing or inactive (a token outlives deactivation, this does not).</summary>
    Task<ProfileDto?> GetProfileAsync(Guid customerId, CancellationToken ct = default);
    Task<ProfileDto?> UpdateProfileAsync(Guid customerId, ProfileInput input, CancellationToken ct = default);

    /// <summary>Null when the current password is wrong (counted like a failed sign-in) or the customer cannot sign in. Success ends every other session: the caller gets a fresh token for this one.</summary>
    Task<PasswordChangeResult?> ChangePasswordAsync(Guid customerId, ChangePasswordInput input, CancellationToken ct = default);

    /// <summary>True while the token's version is the current one, the customer is active and the sign-in exists. Checked on every storefront call.</summary>
    Task<bool> IsSessionCurrentAsync(Guid customerId, int sessionVersion, CancellationToken ct = default);

    /// <summary>
    /// Emails a single-use link to the address if (and only if) an active customer has it. Says nothing either way, so it cannot be
    /// used to find out who is a customer. The same link also CREATES a sign-in for a customer who has none (made by staff or by a
    /// guest order): receiving the email is the proof that the address is theirs.
    /// </summary>
    Task RequestPasswordResetAsync(ForgotPasswordInput input, CancellationToken ct = default);

    /// <summary>False when the link is wrong, used, expired or for another address. Success also clears any lockout.</summary>
    Task<bool> ResetPasswordAsync(ResetPasswordInput input, CancellationToken ct = default);

    /// <summary>False when the link is wrong, used, expired or for another address. Success verifies the address.</summary>
    Task<bool> VerifyEmailAsync(VerifyEmailInput input, CancellationToken ct = default);

    /// <summary>Emails a new verification link if (and only if) an active customer with that address has a sign-in that is not verified. Says nothing either way.</summary>
    Task RequestVerificationAsync(ForgotPasswordInput input, CancellationToken ct = default);
}
