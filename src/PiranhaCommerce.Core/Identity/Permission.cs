namespace PiranhaCommerce.Core.Identity;

/// <summary>
/// One thing a member of staff can be allowed to do. A role is a set of these; <c>Administrator</c> always holds every one, including
/// permissions a package adds later.
/// </summary>
/// <param name="Key">Stable key, such as <c>orders.refund</c>. Stored on roles, so never change one after release.</param>
/// <param name="Title">What the role editor shows.</param>
/// <param name="Group">The heading the role editor lists it under.</param>
/// <param name="Description">One sentence saying what it allows.</param>
/// <param name="Implies">Permissions that come with this one, so a role that can edit can also view.</param>
/// <param name="PerLocation">
/// It is about doing something at a place, so a role given at one location grants it only there. Whatever does the work must ask
/// <see cref="StaffAccess.HasAt"/>; an endpoint or page check only knows that the person holds it somewhere.
/// </param>
public sealed record Permission(string Key, string Title, string Group, string? Description = null, string[]? Implies = null, bool PerLocation = false);
