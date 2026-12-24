namespace PiranhaCommerce.Catalog;

/// <summary>Present when a person's whole-business roles do NOT give their stock and order permissions at every location.</summary>
public class StaffLocationLimit
{
    public Guid UserId { get; set; }
}
