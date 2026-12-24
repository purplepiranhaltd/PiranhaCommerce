namespace PiranhaCommerce.Catalog;

/// <summary>Limits a staff user to certain locations. A user with no rows here is not limited at all.</summary>
public class StaffLocation
{
    public Guid UserId { get; set; }
    public Guid LocationId { get; set; }
}
