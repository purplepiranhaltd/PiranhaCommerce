using PiranhaCommerce.Core.Validation;

namespace PiranhaCommerce.Core.Identity;

/// <summary>
/// The signed-in person making the current call, for rules about what someone may do to themselves. Scoped: the admin sets it for each
/// operation. Left empty by work that no person is behind, such as start-up seeding.
/// </summary>
public sealed class StaffCaller
{
    public Guid? UserId { get; set; }

    /// <summary>Whether that person holds the Administrator role.</summary>
    public bool IsAdministrator { get; set; }

    /// <summary>
    /// Only an administrator may give or take away the Administrator role, or change an administrator's account (or an API key that holds
    /// the role). Call this when a change would do any of those; <paramref name="involvesAdministrator"/> says whether it does.
    /// </summary>
    public void EnsureMayManage(bool involvesAdministrator)
    {
        if (involvesAdministrator && UserId is not null && !IsAdministrator)
            throw new PiranhaCommerceForbiddenException("Only an administrator can do that, because it involves the Administrator role.");
    }
}
