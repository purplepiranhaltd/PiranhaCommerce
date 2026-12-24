namespace PiranhaCommerce.Core.Files;

/// <summary>
/// Where uploaded files live (product images, and later dispute evidence). Nothing here knows about disks or clouds: a package registers its own
/// implementation (local disk, Azure Blob, ...) and replaces the default, which refuses every call. File bytes never go in the database.
/// </summary>
/// <remarks>
/// A key is a path made of segments separated by <c>/</c>, each segment letters, digits, <c>.</c>, <c>-</c> or <c>_</c> (and not <c>.</c> or <c>..</c>),
/// for example <c>products/3f2c.../original</c>. A store must refuse any other key. Callers remember a file's content type themselves.
/// </remarks>
public interface IFileStore
{
    /// <summary>Writes the file, replacing any file with that key.</summary>
    Task SaveAsync(string key, Stream content, CancellationToken ct = default);

    /// <summary>Opens the file for reading, or null when there is none. The caller disposes the stream.</summary>
    Task<Stream?> OpenAsync(string key, CancellationToken ct = default);

    /// <summary>Deletes every file whose key starts with <c>prefix + "/"</c>. Deleting what is not there is not an error.</summary>
    Task DeleteFolderAsync(string prefix, CancellationToken ct = default);
}
