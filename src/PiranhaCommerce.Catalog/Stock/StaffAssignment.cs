namespace PiranhaCommerce.Catalog;

/// <summary>A role a person holds at a location, and optionally at everything inside it.</summary>
public class StaffAssignment
{
    public Guid UserId { get; set; }
    public Guid LocationId { get; set; }
    public Guid RoleId { get; set; }
    public bool PassDown { get; set; }
}
