namespace PiranhaCommerce.Customers;

/// <summary>A single-use emailed token. Only a hash is stored, so a copy of the database cannot reset anyone's password.</summary>
public class CustomerToken
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string Purpose { get; set; } = "PasswordReset";
    public string TokenHash { get; set; } = "";
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset ExpiresUtc { get; set; }
    public DateTimeOffset? UsedUtc { get; set; }
}
