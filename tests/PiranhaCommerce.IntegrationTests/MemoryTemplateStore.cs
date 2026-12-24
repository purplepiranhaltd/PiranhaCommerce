using System.Collections.Concurrent;
using PiranhaCommerce.Email.Smtp;

namespace PiranhaCommerce.IntegrationTests;

/// <summary>An in-memory stand-in for the database store, so the sender can be tested alone.</summary>
internal sealed class MemoryTemplateStore : ISmtpTemplateStore
{
    private readonly ConcurrentDictionary<string, StoredSmtpTemplate> _rows = new();
    public Task<StoredSmtpTemplate?> FindAsync(string key, CancellationToken ct = default) => Task.FromResult(_rows.GetValueOrDefault(key));
    public Task<IReadOnlyList<StoredSmtpTemplate>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<StoredSmtpTemplate>>(_rows.Values.ToList());
    public Task SaveAsync(StoredSmtpTemplate t, CancellationToken ct = default) { _rows[t.Key] = t; return Task.CompletedTask; }
    public Task<bool> DeleteAsync(string key, CancellationToken ct = default) => Task.FromResult(_rows.TryRemove(key, out _));
}
