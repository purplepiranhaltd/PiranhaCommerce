using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Core.Files;

namespace PiranhaCommerce.Storage.AzureBlob;

/// <summary>Keeps each file as a block blob named by its key, in one private container.</summary>
internal sealed class AzureBlobFileStore(IOptions<AzureBlobOptions> options) : IFileStore
{
    private readonly SemaphoreSlim _ready = new(1, 1);
    private BlobContainerClient? _container;

    private async Task<BlobContainerClient> ContainerAsync(CancellationToken ct)
    {
        if (_container is not null) return _container;
        await _ready.WaitAsync(ct);
        try
        {
            if (_container is not null) return _container;
            var o = options.Value;
            var client = !string.IsNullOrWhiteSpace(o.ConnectionString)
                ? new BlobContainerClient(o.ConnectionString, o.Container)
                : !string.IsNullOrWhiteSpace(o.AccountUri)
                    ? new BlobContainerClient(new Uri(new Uri(o.AccountUri), o.Container), new DefaultAzureCredential())
                    : throw new InvalidOperationException("Set PiranhaCommerce:Storage:AzureBlob:ConnectionString, or AccountUri to use the host's Azure identity.");
            await client.CreateIfNotExistsAsync(cancellationToken: ct);
            return _container = client;
        }
        finally { _ready.Release(); }
    }

    public async Task SaveAsync(string key, Stream content, CancellationToken ct = default)
    {
        FileKeys.Validate(key);
        await (await ContainerAsync(ct)).GetBlobClient(key).UploadAsync(content, overwrite: true, ct);
    }

    public async Task<Stream?> OpenAsync(string key, CancellationToken ct = default)
    {
        FileKeys.Validate(key);
        try { return await (await ContainerAsync(ct)).GetBlobClient(key).OpenReadAsync(cancellationToken: ct); }
        catch (RequestFailedException ex) when (ex.Status == 404) { return null; }
    }

    public async Task DeleteFolderAsync(string prefix, CancellationToken ct = default)
    {
        FileKeys.Validate(prefix);
        var container = await ContainerAsync(ct);
        await foreach (var blob in container.GetBlobsAsync(BlobTraits.None, BlobStates.None, prefix + "/", ct))
            await container.GetBlobClient(blob.Name).DeleteIfExistsAsync(cancellationToken: ct);
    }
}
