namespace PiranhaCommerce.Core.Files;

/// <summary>The default store: there is none. Install a storage package (local disk, Azure Blob).</summary>
internal sealed class NoFileStore : IFileStore
{
    private static InvalidOperationException None() => new("No file store is installed. Add a storage plugin, such as PiranhaCommerce.Storage.LocalDisk.");
    public Task SaveAsync(string key, Stream content, CancellationToken ct = default) => throw None();
    public Task<Stream?> OpenAsync(string key, CancellationToken ct = default) => throw None();
    public Task DeleteFolderAsync(string prefix, CancellationToken ct = default) => throw None();
}
