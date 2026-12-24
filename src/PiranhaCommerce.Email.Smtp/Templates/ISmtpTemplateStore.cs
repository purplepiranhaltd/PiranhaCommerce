namespace PiranhaCommerce.Email.Smtp;

/// <summary>Where edited templates live. A seam, so the sender can be tested without a database.</summary>
public interface ISmtpTemplateStore
{
    Task<StoredSmtpTemplate?> FindAsync(string key, CancellationToken ct = default);
    Task<IReadOnlyList<StoredSmtpTemplate>> ListAsync(CancellationToken ct = default);
    Task SaveAsync(StoredSmtpTemplate template, CancellationToken ct = default);
    Task<bool> DeleteAsync(string key, CancellationToken ct = default);
}
