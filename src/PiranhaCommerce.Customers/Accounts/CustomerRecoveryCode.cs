namespace PiranhaCommerce.Customers;

/// <summary>A one-off code for a shopper who has lost their phone. Only a hash is kept.</summary>
public class CustomerRecoveryCode
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string CodeHash { get; set; } = "";
    public DateTimeOffset? UsedUtc { get; set; }
}
