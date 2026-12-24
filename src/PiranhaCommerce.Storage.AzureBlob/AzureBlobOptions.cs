namespace PiranhaCommerce.Storage.AzureBlob;

public sealed class AzureBlobOptions
{
    public const string SectionName = "PiranhaCommerce:Storage:AzureBlob";

    /// <summary>A storage account connection string. Leave empty to sign in with <see cref="AccountUri"/> instead.</summary>
    public string? ConnectionString { get; set; }

    /// <summary>The account address (https://name.blob.core.windows.net), used with the host's Azure identity (a managed identity in Azure, or the developer's own sign-in locally). It needs the Storage Blob Data Contributor role.</summary>
    public string? AccountUri { get; set; }

    /// <summary>The container files go in. It is created if it is missing and the identity may create it. Keep it private: pictures are served through the API.</summary>
    public string Container { get; set; } = "piranhacommerce-files";
}
