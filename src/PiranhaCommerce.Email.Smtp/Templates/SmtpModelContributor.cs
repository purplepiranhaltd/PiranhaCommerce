using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Email.Smtp;

internal sealed class SmtpModelContributor : IModelContributor
{
    public const string Schema = "email";

    public void OnModelCreating(ModelBuilder b)
    {
        b.Entity<SmtpEmailTemplate>(e =>
        {
            e.ToTable("SmtpTemplate", Schema);
            e.HasKey(t => t.Key);
            e.Property(t => t.Key).HasMaxLength(100);
            e.Property(t => t.Subject).HasMaxLength(250);
            e.Property(t => t.UpdatedBy).HasMaxLength(256);
        });
    }
}
