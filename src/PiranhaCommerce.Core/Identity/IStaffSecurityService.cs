namespace PiranhaCommerce.Core.Identity;

/// <summary>
/// The signed-in person's own password and two-factor sign-in (with an authenticator app). Every method acts on the person it is given, so the admin passes
/// the signed-in user's own id and nobody changes someone else's. (A forgotten password or lost phone is dealt with by an administrator through
/// <see cref="IStaffAdminService.SetPasswordAsync"/> and <see cref="IStaffAdminService.ResetTwoFactorAsync"/>.)
/// </summary>
public interface IStaffSecurityService
{
    /// <summary>
    /// Changes the password. Needs the current one, so someone at an unlocked screen cannot do it; a wrong one counts towards the lockout.
    /// The caller must renew the person's own sign-in afterwards, because their other sign-ins are marked out of date.
    /// </summary>
    Task ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken ct = default);

    Task<TwoFactorStatus> GetStatusAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Starts setup: makes a key to put in the app. Nothing changes for sign-in until <see cref="ConfirmSetupAsync"/> succeeds.</summary>
    Task<TwoFactorSetup> BeginSetupAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Checks the first code from the app, turns two-factor on and returns ten recovery codes, shown once.</summary>
    Task<IReadOnlyList<string>> ConfirmSetupAsync(Guid userId, string code, CancellationToken ct = default);

    /// <summary>Turns two-factor off. Needs a current code (or a recovery code), so someone at an unlocked screen cannot do it.</summary>
    Task DisableAsync(Guid userId, string code, CancellationToken ct = default);

    /// <summary>Replaces the recovery codes (the old ones stop working). Needs a current code.</summary>
    Task<IReadOnlyList<string>> NewRecoveryCodesAsync(Guid userId, string code, CancellationToken ct = default);
}
