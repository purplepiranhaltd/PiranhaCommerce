namespace PiranhaCommerce.Customers;

/// <summary>Registering when a verified email is required: no token yet.</summary>
public sealed record VerificationRequiredDto(ProfileDto Profile, bool VerificationRequired);
