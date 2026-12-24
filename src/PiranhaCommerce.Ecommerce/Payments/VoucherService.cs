using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Core.Paging;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class VoucherService(PiranhaCommerceDbContext db, IOptions<EcommerceOptions> options) : IVoucherService
{
    public async Task<PagedResult<VoucherDto>> ListAsync(int? page, int? pageSize, string? search, CancellationToken ct = default)
    {
        var (p, size) = Paging.Normalize(page, pageSize);
        var query = db.Set<GiftVoucher>().AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(v => v.CodeLast4 == s.ToUpper() || (v.Note != null && v.Note.ToLower().Contains(s.ToLower())));
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(v => v.CreatedUtc).ThenBy(v => v.Id).Skip((p - 1) * size).Take(size).ToListAsync(ct);
        return new PagedResult<VoucherDto>(items.Select(ToDto).ToList(), p, size, total);
    }

    public async Task<VoucherDetailDto?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var v = await db.Set<GiftVoucher>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (v is null) return null;
        var entries = await db.Set<VoucherEntry>().AsNoTracking().Where(e => e.VoucherId == id).OrderBy(e => e.CreatedUtc).ThenBy(e => e.Id)
            .Select(e => new VoucherEntryDto(e.Id, e.Amount, e.Kind, e.OrderId, e.Reference, e.Actor, e.CreatedUtc)).ToListAsync(ct);
        return new VoucherDetailDto(ToDto(v), entries);
    }

    public async Task<VoucherDto?> FindByCodeAsync(string code, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var hash = VoucherRules.Hash(code);
        var v = await db.Set<GiftVoucher>().AsNoTracking().FirstOrDefaultAsync(x => x.CodeHash == hash, ct);
        return v is null ? null : ToDto(v);
    }

    public async Task<VoucherIssuedDto> IssueAsync(VoucherIssueInput input, string? actor = null, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        if (input.ExpiresUtc is { } end && end <= DateTimeOffset.UtcNow)
            throw new PiranhaCommerceValidationException(nameof(VoucherIssueInput.ExpiresUtc), "The expiry must be in the future.");

        var code = VoucherRules.NewCode();
        var now = DateTimeOffset.UtcNow;
        var voucher = new GiftVoucher
        {
            CodeHash = VoucherRules.Hash(code), CodeLast4 = VoucherRules.Normalize(code)[^4..],
            InitialValue = input.Value, Balance = input.Value, Currency = options.Value.Currency.ToUpperInvariant(),
            ExpiresUtc = input.ExpiresUtc, Note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim(),
        };
        db.Add(voucher);
        db.Add(new VoucherEntry { VoucherId = voucher.Id, Amount = input.Value, Kind = VoucherEntryKinds.Issued, Actor = actor, CreatedUtc = now });
        await db.SaveChangesAsync(ct); // voucher and its first ledger row, together
        return new VoucherIssuedDto(ToDto(voucher), code);
    }

    public async Task<VoucherDto?> UpdateAsync(Guid id, VoucherUpdateInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        var v = await db.Set<GiftVoucher>().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (v is null) return null;
        v.Active = input.Active;
        v.ExpiresUtc = input.ExpiresUtc;
        v.Note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        v.UpdatedUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return ToDto(v);
    }

    public async Task<VoucherDto?> AdjustAsync(Guid id, VoucherAdjustInput input, string? actor = null, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        if (input.Amount == 0) throw new PiranhaCommerceValidationException(nameof(VoucherAdjustInput.Amount), "Enter an amount other than zero.");
        if (!await db.Set<GiftVoucher>().AnyAsync(v => v.Id == id, ct)) return null;

        var strategy = db.Database.CreateExecutionStrategy();
        var entryId = Guid.NewGuid();
        await strategy.ExecuteInTransactionAsync(
            async token =>
            {
                db.ChangeTracker.Clear();
                // One conditional statement: the balance can never go negative, even with simultaneous spends and adjustments.
                var changed = await db.Set<GiftVoucher>().Where(v => v.Id == id && v.Balance + input.Amount >= 0)
                    .ExecuteUpdateAsync(s => s.SetProperty(v => v.Balance, v => v.Balance + input.Amount).SetProperty(v => v.UpdatedUtc, (DateTimeOffset?)DateTimeOffset.UtcNow), token);
                if (changed == 0) throw new PiranhaCommerceConflictException("That would take the voucher balance below zero.");
                db.Add(new VoucherEntry { Id = entryId, VoucherId = id, Amount = input.Amount, Kind = VoucherEntryKinds.Adjusted, Reference = input.Reason.Trim(), Actor = actor, CreatedUtc = DateTimeOffset.UtcNow });
                await db.SaveChangesAsync(token);
                return true;
            },
            async token => await db.Set<VoucherEntry>().AsNoTracking().AnyAsync(e => e.Id == entryId, token),
            ct);

        var v = await db.Set<GiftVoucher>().AsNoTracking().FirstAsync(x => x.Id == id, ct);
        return ToDto(v);
    }

    private static VoucherDto ToDto(GiftVoucher v) =>
        new(v.Id, v.CodeLast4, v.InitialValue, v.Balance, v.Currency, v.ExpiresUtc, v.Active, v.Note, v.CreatedUtc);
}
