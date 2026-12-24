namespace PiranhaCommerce.Catalog;

/// <summary>A picture ready to send. The caller disposes <see cref="Content"/>.</summary>
public sealed record ImageFile(Stream Content, string ContentType, string ETag);
