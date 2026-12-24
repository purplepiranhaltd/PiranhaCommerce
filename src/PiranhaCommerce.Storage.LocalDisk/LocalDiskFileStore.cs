using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Core.Files;

namespace PiranhaCommerce.Storage.LocalDisk;

/// <summary>Keeps each file at <c>Path/key</c>. Keys are checked (see <see cref="FileKeys"/>) and the final path must stay inside the folder.</summary>
internal sealed class LocalDiskFileStore(IOptions<LocalDiskOptions> options, IWebHostEnvironment env) : IFileStore
{
    private string Root => System.IO.Path.GetFullPath(System.IO.Path.Combine(env.ContentRootPath, options.Value.Path));

    private string PathFor(string key)
    {
        FileKeys.Validate(key);
        var root = Root;
        var full = System.IO.Path.GetFullPath(System.IO.Path.Combine(root, key.Replace('/', System.IO.Path.DirectorySeparatorChar)));
        if (!full.StartsWith(root + System.IO.Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new ArgumentException("That key is outside the file folder.", nameof(key));
        return full;
    }

    public async Task SaveAsync(string key, Stream content, CancellationToken ct = default)
    {
        var path = PathFor(key);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        // Write beside the target, then move: a reader never sees half a file.
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
                await content.CopyToAsync(file, ct);
            File.Move(temp, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    public Task<Stream?> OpenAsync(string key, CancellationToken ct = default)
    {
        var path = PathFor(key);
        return Task.FromResult<Stream?>(File.Exists(path) ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true) : null);
    }

    public Task DeleteFolderAsync(string prefix, CancellationToken ct = default)
    {
        var path = PathFor(prefix);
        if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
        return Task.CompletedTask;
    }
}
