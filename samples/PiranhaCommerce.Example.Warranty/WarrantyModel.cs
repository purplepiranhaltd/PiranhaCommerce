using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Example.Warranty;

internal sealed class WarrantyModel : IModelContributor
{
    public void OnModelCreating(ModelBuilder b) => b.Entity<ProductWarranty>(e =>
    {
        e.ToTable("ProductWarranty", "warranty");
        e.HasKey(x => x.ProductId);
        e.Property(x => x.Terms).HasMaxLength(2000);
        e.HasOne<Product>().WithOne().HasForeignKey<ProductWarranty>(x => x.ProductId).OnDelete(DeleteBehavior.Cascade);
    });
}
