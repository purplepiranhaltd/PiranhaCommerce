namespace PiranhaCommerce.Core.Identity;

/// <param name="SharedKey">The key to type into an authenticator app, in groups of four to be easy to read.</param>
/// <param name="Uri">The same key as an <c>otpauth://</c> address, which phones can open and QR codes carry.</param>
public sealed record TwoFactorSetup(string SharedKey, string Uri);
