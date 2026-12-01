using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Api;
using PiranhaCommerce.Core.Identity;
using PiranhaCommerce.Core.Paging;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Email.Outbox;

/// <summary>One stored email as staff see it. Never includes the data, which can hold a reset link.</summary>
public sealed record EmailOutboxItemDto(Guid Id, string To, string TemplateKey, string Status, int Attempts, string? LastError, DateTimeOffset CreatedUtc, DateTimeOffset? CompletedUtc, DateTimeOffset NextAttemptUtc, bool CanSendAgain);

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

internal sealed class EmailOutboxAdminService(PiranhaCommerceDbContext db, TimeProvider? time = null) : IEmailOutboxAdminService
{
    private static EmailOutboxItemDto ToDto(EmailOutboxItem m) =>
        new(m.Id, m.To, m.TemplateKey, m.Status.ToString(), m.Attempts, m.LastError, m.CreatedUtc, m.CompletedUtc, m.NextAttemptUtc, m.Status == EmailOutboxStatus.Failed && m.VariablesJson != "{}");

    public async Task<PagedResult<EmailOutboxItemDto>> ListAsync(EmailOutboxStatus? status, int? page, int? pageSize, CancellationToken ct = default)
    {
        var (p, size) = Paging.Normalize(page, pageSize);
        var query = db.Set<EmailOutboxItem>().AsNoTracking().AsQueryable();
        if (status is { } s) query = query.Where(m => m.Status == s);
        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(m => m.CreatedUtc).ThenBy(m => m.Id).Skip((p - 1) * size).Take(size).ToListAsync(ct);
        return new PagedResult<EmailOutboxItemDto>(rows.Select(ToDto).ToList(), p, size, total);
    }

    public async Task<EmailOutboxItemDto?> SendAgainAsync(Guid id, CancellationToken ct = default)
    {
        var item = await db.Set<EmailOutboxItem>().AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, ct);
        if (item is null) return null;
        if (item.Status != EmailOutboxStatus.Failed) throw new PiranhaCommerceConflictException("Only a failed email can be sent again.");
        if (item.VariablesJson == "{}") throw new PiranhaCommerceConflictException("Its data was removed after a few days, so it cannot be sent again. Ask for the email again.");
        var now = (time ?? TimeProvider.System).GetUtcNow();
        // Conditional, so two people pressing it at once queue it once.
        var changed = await db.Set<EmailOutboxItem>().Where(m => m.Id == id && m.Status == EmailOutboxStatus.Failed)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, EmailOutboxStatus.Pending).SetProperty(m => m.Attempts, 0).SetProperty(m => m.NextAttemptUtc, now)
                .SetProperty(m => m.LockedUntilUtc, (DateTimeOffset?)null).SetProperty(m => m.CompletedUtc, (DateTimeOffset?)null), ct);
        if (changed == 0) throw new PiranhaCommerceConflictException("Only a failed email can be sent again.");
        db.ChangeTracker.Clear();
        return ToDto(await db.Set<EmailOutboxItem>().AsNoTracking().FirstAsync(m => m.Id == id, ct));
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        if (!await db.Set<EmailOutboxItem>().AnyAsync(m => m.Id == id, ct)) return false;
        if (await db.Set<EmailOutboxItem>().Where(m => m.Id == id && m.Status != EmailOutboxStatus.Pending).ExecuteDeleteAsync(ct) == 0)
            throw new PiranhaCommerceConflictException("It is still waiting to be sent.");
        return true;
    }
}

internal sealed class EmailOutboxApiEndpoints : IApiEndpointContributor
{
    public void MapEndpoints(IEndpointRouteBuilder api)
    {
        // Customers' addresses: staff who may change shop settings only, for reading as well.
        var g = api.MapGroup("/email/outbox").WithTags("Email").RequirePermission(Permissions.SettingsManage);
        g.MapGet("/", async (EmailOutboxStatus? status, int? page, int? pageSize, IEmailOutboxAdminService svc, CancellationToken ct) => Results.Ok(await svc.ListAsync(status, page, pageSize, ct)));
        g.MapPost("/{id:guid}/send-again", async (Guid id, IEmailOutboxAdminService svc, CancellationToken ct) => await svc.SendAgainAsync(id, ct) is { } m ? Results.Ok(m) : Results.NotFound());
        g.MapDelete("/{id:guid}", async (Guid id, IEmailOutboxAdminService svc, CancellationToken ct) => await svc.DeleteAsync(id, ct) ? Results.NoContent() : Results.NotFound());
    }
}
