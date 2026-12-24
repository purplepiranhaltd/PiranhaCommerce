using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class ShippingCarrierService(PiranhaCommerceDbContext db) : IShippingCarrierService
{
    public async Task<IReadOnlyList<ShippingCarrierDto>> ListAsync(bool activeOnly, CancellationToken ct = default) =>
        await db.Set<ShippingCarrier>().AsNoTracking().Where(c => !activeOnly || c.Active).OrderBy(c => c.Name).ThenBy(c => c.Id)
            .Select(c => new ShippingCarrierDto(c.Id, c.Name, c.TrackingUrlTemplate, c.Active)).ToListAsync(ct);

    public async Task<ShippingCarrierDto?> GetAsync(Guid id, CancellationToken ct = default) =>
        await db.Set<ShippingCarrier>().AsNoTracking().Where(c => c.Id == id).Select(c => new ShippingCarrierDto(c.Id, c.Name, c.TrackingUrlTemplate, c.Active)).FirstOrDefaultAsync(ct);

    public async Task<ShippingCarrierDto> CreateAsync(ShippingCarrierInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        var c = new ShippingCarrier { Name = input.Name.Trim() };
        Apply(c, input);
        db.Add(c);
        await db.SaveChangesAsync(ct);
        return ToDto(c);
    }

    public async Task<ShippingCarrierDto?> UpdateAsync(Guid id, ShippingCarrierInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        var c = await db.Set<ShippingCarrier>().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) return null;
        Apply(c, input);
        c.UpdatedUtc = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return ToDto(c);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) => await db.DeleteTrackedAsync<ShippingCarrier>(c => c.Id == id, ct) > 0;

    private static void Apply(ShippingCarrier c, ShippingCarrierInput i)
    {
        c.Name = i.Name.Trim();
        c.TrackingUrlTemplate = string.IsNullOrWhiteSpace(i.TrackingUrlTemplate) ? null : i.TrackingUrlTemplate.Trim();
        c.Active = i.Active;
    }

    private static ShippingCarrierDto ToDto(ShippingCarrier c) => new(c.Id, c.Name, c.TrackingUrlTemplate, c.Active);
}
