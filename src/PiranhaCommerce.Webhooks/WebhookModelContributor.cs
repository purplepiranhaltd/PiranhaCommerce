using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Webhooks;

internal sealed class WebhookModelContributor : IModelContributor
{
    private const string Schema = "webhooks";

    public void OnModelCreating(ModelBuilder b)
    {
        b.Entity<WebhookEndpoint>(e =>
        {
            e.ToTable("WebhookEndpoint", Schema);
            e.Property(x => x.Url).HasMaxLength(500).IsRequired();
            e.Property(x => x.Description).HasMaxLength(200);
            e.Property(x => x.Secret).HasMaxLength(100).IsRequired();
            e.Property(x => x.EventTypes).HasMaxLength(4000).IsRequired();
        });
        b.Entity<WebhookEvent>(e =>
        {
            e.ToTable("WebhookEvent", Schema);
            e.Property(x => x.Type).HasMaxLength(100).IsRequired();
            e.Property(x => x.Payload).IsRequired();
            e.HasIndex(x => new { x.FannedOut, x.OccurredUtc });
        });
        b.Entity<WebhookDelivery>(e =>
        {
            e.ToTable("WebhookDelivery", Schema);
            e.Property(x => x.EventType).HasMaxLength(100).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.LastError).HasMaxLength(500);
            e.Property(x => x.LastResponse).HasMaxLength(1000);
            e.HasIndex(x => new { x.Status, x.NextAttemptUtc });
            e.HasIndex(x => new { x.EndpointId, x.CreatedUtc });
            e.HasIndex(x => x.EventId);
            e.HasOne<WebhookEndpoint>().WithMany().HasForeignKey(x => x.EndpointId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
