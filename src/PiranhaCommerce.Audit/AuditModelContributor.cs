using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Audit;

internal sealed class AuditModelContributor : IModelContributor
{
    public void OnModelCreating(ModelBuilder b) => b.Entity<AuditEntry>(e =>
    {
        e.ToTable("AuditEntry", "audit");
        e.Property(a => a.Actor).HasMaxLength(256);
        e.Property(a => a.Action).HasConversion<string>().HasMaxLength(20);
        e.Property(a => a.EntityType).HasMaxLength(100).IsRequired();
        e.Property(a => a.EntityId).HasMaxLength(200).IsRequired();
        e.Property(a => a.Label).HasMaxLength(200);
        e.Property(a => a.Changes).IsRequired();
        e.HasIndex(a => a.WhenUtc);
        e.HasIndex(a => new { a.EntityType, a.EntityId, a.WhenUtc });
        e.HasIndex(a => new { a.Actor, a.WhenUtc });
    });
}
