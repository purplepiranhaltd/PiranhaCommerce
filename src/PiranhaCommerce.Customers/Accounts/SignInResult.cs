namespace PiranhaCommerce.Customers;

/// <param name="SetupToken">For <see cref="SignInStatus.TwoFactorSetupRequired"/>: lets them set it up and sign in.</param>
/// <param name="Challenge">For <see cref="SignInStatus.TwoFactorRequired"/>: proof, for five minutes, that the password was right, so a shop can ask for the code on a second page without holding the password. Give it to <see cref="ICustomerTwoFactorService.CompleteChallengeAsync"/>.</param>
public sealed record SignInResult(SignInStatus Status, Guid? CustomerId, string? Email, int SessionVersion = 0, string? SetupToken = null, string? Challenge = null);
