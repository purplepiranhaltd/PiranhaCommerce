using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;
using PiranhaCommerce.Ecommerce;

namespace PiranhaCommerce.Tax.Manual;

internal sealed class ManualTaxModelContributor : IModelContributor
{
    public void OnModelCreating(ModelBuilder b) => b.Entity<TaxRule>(e =>
    {
        // The table kept its name (and schema) from when these rates were part of the online store package.
        e.ToTable("TaxRule", "ecom");
        e.HasIndex(r => new { r.TaxClassId, r.CountryCode }).IsUnique(); // one rule per class per country
        e.HasOne<TaxClass>().WithMany().HasForeignKey(r => r.TaxClassId).OnDelete(DeleteBehavior.Restrict);
        e.Property(r => r.CountryCode).HasMaxLength(2);
        e.Property(r => r.Name).HasMaxLength(50);
        e.Property(r => r.Rate).HasPrecision(9, 4);
    });
}
