using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Email.Outbox;

internal sealed class EmailOutboxModelContributor : IModelContributor
{
    public void OnModelCreating(ModelBuilder b) => b.Entity<EmailOutboxItem>(e =>
    {
        e.ToTable("EmailOutbox", "email");
        e.Property(x => x.To).HasMaxLength(320).IsRequired();
        e.Property(x => x.TemplateKey).HasMaxLength(100).IsRequired();
        e.Property(x => x.VariablesJson).IsRequired();
        e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        e.Property(x => x.LastError).HasMaxLength(500);
        e.HasIndex(x => new { x.Status, x.NextAttemptUtc });
    });
}
