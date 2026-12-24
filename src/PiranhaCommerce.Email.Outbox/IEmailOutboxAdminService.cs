using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Core.Paging;

namespace PiranhaCommerce.Email.Outbox;

public interface IEmailOutboxAdminService
{
    /// <summary>Stored emails, newest first: failed, waiting to be sent (pending), sent, or all when <paramref name="status"/> is null.</summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<PagedResult<EmailOutboxItemDto>> ListAsync(EmailOutboxStatus? status, int? page, int? pageSize, CancellationToken ct = default);

    /// <summary>Puts a failed email back to be sent, with a full set of tries. Null when it does not exist. Throws a conflict when it is not failed or its data has been removed (ask for the email again).</summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<EmailOutboxItemDto?> SendAgainAsync(Guid id, CancellationToken ct = default);

    /// <summary>Deletes a stored email that is not waiting to be sent. False when it does not exist.</summary>
    [RequiresPermission(Permissions.SettingsManage)]
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}
