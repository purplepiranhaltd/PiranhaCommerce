namespace PiranhaCommerce.Customers;

/// <param name="Secret">The key to type into an authenticator app, in groups of four.</param>
/// <param name="OtpAuthUri">The same key as an <c>otpauth://</c> address: draw it as a QR code for the app to scan.</param>
public sealed record TwoFactorSetupDto(string Secret, string OtpAuthUri);
