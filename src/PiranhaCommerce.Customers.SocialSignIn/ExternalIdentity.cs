namespace PiranhaCommerce.Customers.SocialSignIn;

/// <summary>Who the provider says someone is. <paramref name="Subject"/> never changes for an account, unlike the email address.</summary>
public sealed record ExternalIdentity(string Subject, string? Email, bool EmailVerified, string? FirstName, string? LastName);
