namespace PiranhaCommerce.Ecommerce;

/// <summary>An opened document. The caller disposes <see cref="Content"/>.</summary>
public sealed record DisputeFileDownload(Stream Content, string ContentType, string FileName);
