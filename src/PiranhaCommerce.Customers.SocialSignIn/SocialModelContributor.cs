using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Customers.SocialSignIn;

internal sealed class SocialModelContributor : IModelContributor
{
    public void OnModelCreating(Microsoft.EntityFrameworkCore.ModelBuilder b)
    {
        b.Entity<CustomerExternalLogin>(e =>
        {
            e.ToTable("CustomerExternalLogin", "customer");
            e.Property(x => x.Provider).HasMaxLength(40).IsRequired();
            e.Property(x => x.Subject).HasMaxLength(256).IsRequired();
            e.Property(x => x.Email).HasMaxLength(256);
            e.HasIndex(x => new { x.Provider, x.Subject }).IsUnique(); // one social account belongs to one customer
            e.HasIndex(x => new { x.CustomerId, x.Provider }).IsUnique(); // and a customer has one account at each provider
            e.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
