using Microsoft.EntityFrameworkCore;

namespace PiranhaCommerce.Customers;

internal sealed partial class CustomerAccountService : ICustomerSignInAdminService
{
    private static SignInState StateOf(bool hasLogin, bool active, DateTimeOffset? lockoutEnd, DateTimeOffset now)
        => !hasLogin ? SignInState.None
         : !active ? SignInState.Disabled
         : lockoutEnd is { } until && until > now ? SignInState.Locked
         : SignInState.Active;

    public async Task<CustomerSignInDto?> GetAsync(Guid customerId, CancellationToken ct = default)
    {
        var row = await (
            from c in db.Set<Customer>().AsNoTracking()
            where c.Id == customerId
            join l in db.Set<CustomerLogin>().AsNoTracking() on c.Id equals l.CustomerId into logins
            from l in logins.DefaultIfEmpty()
            select new
            {
                c.Active, HasLogin = l != null,
                LockoutEnd = l != null ? l.LockoutEnd : null,
                Failed = l != null ? l.AccessFailedCount : 0,
                Created = l != null ? (DateTimeOffset?)l.CreatedUtc : null,
                Changed = l != null ? (DateTimeOffset?)l.PasswordChangedUtc : null,
                Verified = l != null ? l.EmailVerifiedUtc : null,
            }).FirstOrDefaultAsync(ct);
        if (row is null) return null;
        var twoFactor = await db.Set<CustomerTwoFactor>().AsNoTracking().AnyAsync(t => t.CustomerId == customerId && t.EnabledUtc != null, ct);

        var now = DateTimeOffset.UtcNow;
        var state = StateOf(row.HasLogin, row.Active, row.LockoutEnd, now);
        return new CustomerSignInDto(customerId, state, row.HasLogin, row.Active,
            state == SignInState.Locked ? row.LockoutEnd : null, row.Failed, row.Created, row.Changed, row.Verified, twoFactor);
    }

    public async Task<IReadOnlyDictionary<Guid, SignInState>> GetStatesAsync(IReadOnlyCollection<Guid> customerIds, CancellationToken ct = default)
    {
        if (customerIds.Count == 0) return new Dictionary<Guid, SignInState>();
        var rows = await (
            from c in db.Set<Customer>().AsNoTracking()
            where customerIds.Contains(c.Id)
            join l in db.Set<CustomerLogin>().AsNoTracking() on c.Id equals l.CustomerId into logins
            from l in logins.DefaultIfEmpty()
            select new { c.Id, c.Active, HasLogin = l != null, LockoutEnd = l != null ? l.LockoutEnd : null }).ToListAsync(ct);
        var now = DateTimeOffset.UtcNow;
        return rows.ToDictionary(r => r.Id, r => StateOf(r.HasLogin, r.Active, r.LockoutEnd, now));
    }

    internal async Task RecordAsync(Guid customerId, string action, string? actor, string? detail, CancellationToken ct)
    {
        db.Add(new CustomerSignInEvent { CustomerId = customerId, OccurredUtc = DateTimeOffset.UtcNow, Actor = actor, Action = action, Detail = detail });
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); } // the customer was erased a moment ago: there is nothing left to record against
    }

    public async Task<bool> UnlockAsync(Guid customerId, string? actor = null, CancellationToken ct = default)
    {
        var done = await db.Set<CustomerLogin>().Where(l => l.CustomerId == customerId)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.LockoutEnd, (DateTimeOffset?)null).SetProperty(l => l.AccessFailedCount, 0), ct) > 0;
        if (done) await RecordAsync(customerId, "unlocked", actor, null, ct);
        return done;
    }

    public async Task<bool> SignOutEverywhereAsync(Guid customerId, string? actor = null, CancellationToken ct = default)
    {
        var done = await db.Set<CustomerLogin>().Where(l => l.CustomerId == customerId)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.SessionVersion, l => l.SessionVersion + 1), ct) > 0;
        if (done) await RecordAsync(customerId, "signed-out", actor, null, ct);
        return done;
    }

    public async Task<IReadOnlyList<SignInEventDto>?> HistoryAsync(Guid customerId, int limit = 50, CancellationToken ct = default)
    {
        if (!await db.Set<Customer>().AnyAsync(c => c.Id == customerId, ct)) return null;
        return await db.Set<CustomerSignInEvent>().AsNoTracking().Where(e => e.CustomerId == customerId)
            .OrderByDescending(e => e.OccurredUtc).ThenByDescending(e => e.Id).Take(Math.Clamp(limit, 1, 500))
            .Select(e => new SignInEventDto(e.OccurredUtc, e.Actor, e.Action, e.Detail)).ToListAsync(ct);
    }

    public async Task<ResetLinkOutcome?> SendResetLinkAsync(Guid customerId, string? actor = null, CancellationToken ct = default)
    {
        var customer = await db.Set<Customer>().AsNoTracking().Where(c => c.Id == customerId).Select(c => new { c.Email, c.Active }).FirstOrDefaultAsync(ct);
        if (customer is null) return null;
        var outcome = customer.Active ? await SendResetLinkCoreAsync(customerId, customer.Email, ct) : ResetLinkOutcome.Inactive;
        await RecordAsync(customerId, "reset-link", actor, outcome.ToString(), ct); // attempts are recorded too, not just successes
        return outcome;
    }

    public async Task<bool> ResetTwoFactorAsync(Guid customerId, string? actor = null, CancellationToken ct = default)
    {
        await db.Set<CustomerRecoveryCode>().Where(r => r.CustomerId == customerId).ExecuteDeleteAsync(ct);
        var removed = await db.Set<CustomerTwoFactor>().Where(t => t.CustomerId == customerId).ExecuteDeleteAsync(ct) > 0;
        if (removed) await RecordAsync(customerId, "two-factor-reset", actor, null, ct);
        return removed;
    }

    public async Task<bool> MarkEmailVerifiedAsync(Guid customerId, string? actor = null, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var done = await db.Set<CustomerLogin>().Where(l => l.CustomerId == customerId && l.EmailVerifiedUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.EmailVerifiedUtc, (DateTimeOffset?)now), ct) > 0;
        if (done) await RecordAsync(customerId, "email-verified", actor, "by staff", ct);
        return done;
    }

    public async Task<bool> RemoveAsync(Guid customerId, string? actor = null, CancellationToken ct = default)
    {
        // Links first: the other way round, a link used between the two steps would put the sign-in straight back.
        var now = DateTimeOffset.UtcNow;
        await db.Set<CustomerToken>().Where(t => t.CustomerId == customerId && t.UsedUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedUtc, (DateTimeOffset?)now), ct);
        var removed = await db.Set<CustomerLogin>().Where(l => l.CustomerId == customerId).ExecuteDeleteAsync(ct) > 0;
        if (removed) await RecordAsync(customerId, "sign-in-removed", actor, null, ct);
        return removed;
    }
}
