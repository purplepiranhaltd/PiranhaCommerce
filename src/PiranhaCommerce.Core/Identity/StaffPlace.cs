namespace PiranhaCommerce.Core.Identity;

/// <summary>A location, for choosing where to give a role. In tree order; <paramref name="Depth"/> is 0 for the top.</summary>
public sealed record StaffPlace(Guid Id, string Code, string Name, int Depth, bool Active);
