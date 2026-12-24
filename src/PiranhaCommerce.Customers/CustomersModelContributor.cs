using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Customers;

internal sealed class CustomersModelContributor : IModelContributor
{
    public const string Schema = "customer";

    public void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Customer>(e =>
        {
            e.ToTable("Customer", Schema);
            e.Property(c => c.Email).HasMaxLength(256).IsRequired();
            e.Property(c => c.NormalizedEmail).HasMaxLength(256).IsRequired();
            e.Property(c => c.FirstName).HasMaxLength(100);
            e.Property(c => c.LastName).HasMaxLength(100);
            e.Property(c => c.Phone).HasMaxLength(40);
            e.Property(c => c.Notes).HasMaxLength(2000);
            e.HasIndex(c => c.NormalizedEmail).IsUnique(); // one customer per email, whatever the letter case, on every provider
        });

        b.Entity<CustomerGroup>(e =>
        {
            e.ToTable("CustomerGroup", Schema);
            e.Property(g => g.Name).HasMaxLength(100).IsRequired();
            e.Property(g => g.NormalizedName).HasMaxLength(100).IsRequired();
            e.Property(g => g.Description).HasMaxLength(500);
            e.Property(g => g.DiscountPercent).HasPrecision(5, 2).HasDefaultValue(0m);
            e.HasIndex(g => g.NormalizedName).IsUnique();
        });

        b.Entity<CustomerGroupMember>(e =>
        {
            e.ToTable("CustomerGroupMember", Schema);
            e.Property(m => m.AddedBy).HasMaxLength(256);
            e.HasIndex(m => new { m.GroupId, m.CustomerId }).IsUnique();
            e.HasIndex(m => m.CustomerId);
            e.HasOne<CustomerGroup>().WithMany().HasForeignKey(m => m.GroupId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Customer>().WithMany().HasForeignKey(m => m.CustomerId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<CustomerErasure>(e =>
        {
            e.ToTable("CustomerErasure", Schema);
            e.Property(x => x.Actor).HasMaxLength(256);
            e.Property(x => x.Details).HasMaxLength(500);
            e.HasIndex(x => x.CustomerId);
        });

        b.Entity<CustomerSignInEvent>(e =>
        {
            e.ToTable("CustomerSignInEvent", Schema);
            e.Property(x => x.Actor).HasMaxLength(256);
            e.Property(x => x.Action).HasMaxLength(32).IsRequired();
            e.Property(x => x.Detail).HasMaxLength(200);
            e.HasIndex(x => new { x.CustomerId, x.OccurredUtc });
            e.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<CustomerLogin>(e =>
        {
            e.ToTable("CustomerLogin", Schema);
            e.HasKey(l => l.CustomerId);
            e.Property(l => l.PasswordHash).HasMaxLength(512).IsRequired();
            e.Property(l => l.SessionVersion).HasDefaultValue(0);
            e.HasOne<Customer>().WithOne().HasForeignKey<CustomerLogin>(l => l.CustomerId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<CustomerTwoFactor>(e =>
        {
            e.ToTable("CustomerTwoFactor", Schema);
            e.HasKey(t => t.CustomerId);
            e.Property(t => t.SecretKey).HasMaxLength(64).IsRequired();
            e.HasOne<Customer>().WithOne().HasForeignKey<CustomerTwoFactor>(t => t.CustomerId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<CustomerRecoveryCode>(e =>
        {
            e.ToTable("CustomerRecoveryCode", Schema);
            e.HasKey(r => r.Id);
            e.Property(r => r.CodeHash).HasMaxLength(64).IsRequired();
            e.HasIndex(r => new { r.CustomerId, r.CodeHash });
            e.HasOne<Customer>().WithMany().HasForeignKey(r => r.CustomerId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<CustomerRefreshToken>(e =>
        {
            e.ToTable("CustomerRefreshToken", Schema);
            e.HasKey(x => x.Id);
            e.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            e.Property(x => x.UserAgent).HasMaxLength(200);
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasIndex(x => x.FamilyId);
            e.HasIndex(x => new { x.CustomerId, x.ExpiresUtc });
            e.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<CustomerToken>(e =>
        {
            e.ToTable("CustomerToken", Schema);
            e.Property(x => x.Purpose).HasMaxLength(32).IsRequired();
            e.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            e.HasIndex(x => new { x.CustomerId, x.CreatedUtc });
            e.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<CustomerAddress>(e =>
        {
            e.ToTable("CustomerAddress", Schema);
            e.Property(a => a.Label).HasMaxLength(100);
            e.Property(a => a.Recipient).HasMaxLength(200);
            e.Property(a => a.Line1).HasMaxLength(200).IsRequired();
            e.Property(a => a.Line2).HasMaxLength(200);
            e.Property(a => a.City).HasMaxLength(100).IsRequired();
            e.Property(a => a.Region).HasMaxLength(100);
            e.Property(a => a.PostalCode).HasMaxLength(20);
            e.Property(a => a.CountryCode).HasMaxLength(2).IsRequired();
            e.HasIndex(a => a.CustomerId);
            e.HasOne<Customer>().WithMany().HasForeignKey(a => a.CustomerId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
