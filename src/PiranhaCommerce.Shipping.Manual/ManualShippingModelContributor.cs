using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Shipping.Manual;

internal sealed class ManualShippingModelContributor : IModelContributor
{
    public void OnModelCreating(ModelBuilder b) => b.Entity<ManualShippingRate>(e =>
    {
        // The table kept its name (and schema) from when these rates were part of the online store package.
        e.ToTable("ShippingRate", "ecom");
        e.Property(r => r.CountryCode).HasMaxLength(2);
        e.Property(r => r.Price).HasPrecision(18, 4);
        e.Property(r => r.MinGoodsValue).HasPrecision(18, 4);
        e.Property(r => r.MaxGoodsValue).HasPrecision(18, 4);
        e.Property(r => r.PercentOfGoods).HasPrecision(9, 4);
        e.Property(r => r.PerKg).HasPrecision(18, 4);
        e.HasIndex(r => new { r.ShippingMethodId, r.CountryCode });
        e.HasIndex(r => r.ZoneId);
        e.HasOne<ShippingMethod>().WithMany().HasForeignKey(r => r.ShippingMethodId).OnDelete(DeleteBehavior.Cascade);
        // A zone that rates use cannot be deleted from under them: that would change which methods are offered.
        e.HasOne<ShippingZone>().WithMany().HasForeignKey(r => r.ZoneId).OnDelete(DeleteBehavior.Restrict);
    });
}
