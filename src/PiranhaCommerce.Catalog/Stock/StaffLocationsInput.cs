namespace PiranhaCommerce.Catalog;

public sealed class StaffLocationsInput
{
    /// <summary>The locations this user is limited to. Empty removes the limit (they can act at every location).</summary>
    public List<Guid> LocationIds { get; set; } = [];
}
