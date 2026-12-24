using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Email.Smtp;

internal sealed class EfSmtpTemplateStore(PiranhaCommerceDbContext db) : ISmtpTemplateStore
{
    private static StoredSmtpTemplate ToStored(SmtpEmailTemplate t) => new(t.Key, t.Subject, t.TextBody, t.HtmlBody, t.UpdatedUtc, t.UpdatedBy);

    public async Task<StoredSmtpTemplate?> FindAsync(string key, CancellationToken ct = default)
    {
        var t = await db.Set<SmtpEmailTemplate>().AsNoTracking().FirstOrDefaultAsync(x => x.Key == key, ct);
        return t is null ? null : ToStored(t);
    }

    public async Task<IReadOnlyList<StoredSmtpTemplate>> ListAsync(CancellationToken ct = default) =>
        (await db.Set<SmtpEmailTemplate>().AsNoTracking().ToListAsync(ct)).Select(ToStored).ToList();

    public async Task SaveAsync(StoredSmtpTemplate t, CancellationToken ct = default)
    {
        // Update in place; insert only when there is no row. Two people saving at once: the later write wins, which is what editing a template means.
        var changed = await db.Set<SmtpEmailTemplate>().Where(x => x.Key == t.Key).ExecuteUpdateAsync(s => s
            .SetProperty(x => x.Subject, t.Subject).SetProperty(x => x.TextBody, t.TextBody).SetProperty(x => x.HtmlBody, t.HtmlBody)
            .SetProperty(x => x.UpdatedUtc, t.UpdatedUtc).SetProperty(x => x.UpdatedBy, t.UpdatedBy), ct);
        if (changed > 0) return;

        db.Add(new SmtpEmailTemplate { Key = t.Key, Subject = t.Subject, TextBody = t.TextBody, HtmlBody = t.HtmlBody, UpdatedUtc = t.UpdatedUtc, UpdatedBy = t.UpdatedBy });
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException)
        {
            // A simultaneous first save created it: update that one instead.
            db.ChangeTracker.Clear();
            await db.Set<SmtpEmailTemplate>().Where(x => x.Key == t.Key).ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Subject, t.Subject).SetProperty(x => x.TextBody, t.TextBody).SetProperty(x => x.HtmlBody, t.HtmlBody)
                .SetProperty(x => x.UpdatedUtc, t.UpdatedUtc).SetProperty(x => x.UpdatedBy, t.UpdatedBy), ct);
        }
    }

    public async Task<bool> DeleteAsync(string key, CancellationToken ct = default) =>
        await db.Set<SmtpEmailTemplate>().Where(x => x.Key == key).ExecuteDeleteAsync(ct) > 0;
}
