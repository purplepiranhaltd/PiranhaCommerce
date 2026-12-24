namespace PiranhaCommerce.Customers;

/// <summary>The result of a successful password change: the version a fresh token for the device that changed it must carry.</summary>
public sealed record PasswordChangeResult(string Email, int SessionVersion);
