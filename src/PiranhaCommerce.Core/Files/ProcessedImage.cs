namespace PiranhaCommerce.Core.Files;

/// <summary>What the image processor learned about, or made from, an image.</summary>
public sealed record ProcessedImage(byte[] Bytes, string ContentType, int Width, int Height);
