using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Core.Files;
using PiranhaCommerce.Core.Paging;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed partial class DisputeService(PiranhaCommerceDbContext db, IEnumerable<IDisputeEvidenceGateway> evidenceGateways, IFileStore files, IOptions<DisputeFileOptions> fileOptions, OrderAccess access) : IDisputeService
{
    public async Task<PaymentDisputeDto?> SubmitEvidenceAsync(Guid disputeId, DisputeEvidenceInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        var d = await db.Set<PaymentDispute>().AsNoTracking().FirstOrDefaultAsync(x => x.Id == disputeId, ct);
        if (d is null) return null;
        if (d.Status != DisputeStatus.Open) throw new PiranhaCommerceConflictException("This dispute has already been decided.");
        if (d.EvidenceSubmittedUtc is not null) throw new PiranhaCommerceConflictException("Evidence has already been sent to the bank for this dispute and cannot be changed.");
        var documents = await DocumentsAsync(d.Id, ct);
        if (documents.Count == 0 && string.IsNullOrWhiteSpace(input.ProductDescription + input.CustomerName + input.CustomerEmail + input.ShippingAddress + input.ShippingCarrier + input.TrackingNumber + input.Notes) && input.ShippingDate is null)
            throw new PiranhaCommerceValidationException(nameof(DisputeEvidenceInput.Notes), "Give at least some evidence.");
        var gateway = evidenceGateways.FirstOrDefault(g => string.Equals(g.Name, d.Provider, StringComparison.OrdinalIgnoreCase))
            ?? throw new PiranhaCommerceValidationException(nameof(PaymentDisputeDto.Provider), $"Evidence for {d.Provider} disputes has to be sent in the provider's own dashboard.");

        try
        {
            await gateway.SubmitEvidenceAsync(d.Reference, new DisputeEvidence(
                Clean(input.ProductDescription), Clean(input.CustomerName), Clean(input.CustomerEmail), Clean(input.ShippingAddress), Clean(input.ShippingCarrier),
                Clean(input.TrackingNumber), input.ShippingDate, Clean(input.Notes), input.Submit, documents), ct);
        }
        catch (GatewayException ex)
        {
            throw new PiranhaCommerceConflictException("The payment provider did not accept the evidence: " + ex.Message);
        }

        if (input.Submit)
            await db.Set<PaymentDispute>().Where(x => x.Id == d.Id && x.EvidenceSubmittedUtc == null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.EvidenceSubmittedUtc, (DateTimeOffset?)DateTimeOffset.UtcNow), ct);
        return (await ToDtosAsync([await db.Set<PaymentDispute>().AsNoTracking().FirstAsync(x => x.Id == d.Id, ct)], ct))[0];
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    public async Task<PagedResult<PaymentDisputeDto>> ListAsync(DisputeStatus? status, int? page, int? pageSize, CancellationToken ct = default)
    {
        var (p, size) = Paging.Normalize(page, pageSize);
        var query = db.Set<PaymentDispute>().AsNoTracking().Where(d => status == null || d.Status == status);
        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(d => d.OpenedUtc).ThenBy(d => d.Id).Skip((p - 1) * size).Take(size).ToListAsync(ct);
        return new PagedResult<PaymentDisputeDto>(await ToDtosAsync(rows, ct), p, size, total);
    }

    public async Task<IReadOnlyList<PaymentDisputeDto>?> ListForOrderAsync(Guid orderId, CancellationToken ct = default)
    {
        if (!await access.SeesAsync(orderId, ct)) return null;
        var rows = await db.Set<PaymentDispute>().AsNoTracking().Where(d => d.OrderId == orderId).OrderByDescending(d => d.OpenedUtc).ThenBy(d => d.Id).ToListAsync(ct);
        return await ToDtosAsync(rows, ct);
    }

    public Task<int> OpenCountAsync(CancellationToken ct = default) => db.Set<PaymentDispute>().AsNoTracking().CountAsync(d => d.Status == DisputeStatus.Open, ct);

    private async Task<IReadOnlyList<PaymentDisputeDto>> ToDtosAsync(IReadOnlyList<PaymentDispute> rows, CancellationToken ct)
    {
        var ids = rows.Select(r => r.OrderId).Distinct().ToList();
        var numbers = await db.Set<Order>().AsNoTracking().Where(o => ids.Contains(o.Id)).Select(o => new { o.Id, o.Number }).ToDictionaryAsync(o => o.Id, o => o.Number, ct);
        return rows.Select(d => new PaymentDisputeDto(d.Id, d.Provider, d.Reference, d.OrderId, OrderNumbers.Format(numbers.GetValueOrDefault(d.OrderId)), d.Amount, d.Currency,
            d.Status, d.Reason, d.OpenedUtc, d.RespondByUtc, d.ClosedUtc, d.Fee, d.EvidenceSubmittedUtc)).ToList();
    }
}
