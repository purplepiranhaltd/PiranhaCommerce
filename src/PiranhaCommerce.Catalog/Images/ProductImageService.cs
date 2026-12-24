using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Core.Files;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Catalog;

internal sealed class ProductImageService(PiranhaCommerceDbContext db, IFileStore store, IOptions<ImageOptions> options, IImageProcessor? processor = null) : IProductImageService
{
    public const string UrlPrefix = ProductImageUrls.Prefix;

    private static string Folder(Guid productId, Guid imageId) => $"products/{productId}/{imageId}";

    public async Task<ProductImagesDto?> ListAsync(Guid productId, CancellationToken ct = default)
    {
        if (!await db.Set<Product>().AnyAsync(p => p.Id == productId, ct)) return null;
        var own = await db.Set<ProductImage>().AsNoTracking().Where(i => i.ProductId == productId).OrderBy(i => i.Position).ThenBy(i => i.CreatedUtc).ToListAsync(ct);
        if (own.Count > 0) return new ProductImagesDto(productId, false, own.Select(ToDto).ToList());

        var parentId = await db.Set<ProductVariant>().AsNoTracking().Where(v => v.ProductId == productId).Select(v => (Guid?)v.ParentProductId).FirstOrDefaultAsync(ct);
        if (parentId is null) return new ProductImagesDto(productId, false, []);
        var inherited = await db.Set<ProductImage>().AsNoTracking().Where(i => i.ProductId == parentId).OrderBy(i => i.Position).ThenBy(i => i.CreatedUtc).ToListAsync(ct);
        return new ProductImagesDto(productId, inherited.Count > 0, inherited.Select(ToDto).ToList());
    }

    public async Task<ProductImageDto?> AddAsync(Guid productId, Stream content, string? fileName, string? altText, CancellationToken ct = default)
    {
        var opts = options.Value;
        if (!await db.Set<Product>().AnyAsync(p => p.Id == productId, ct)) return null;
        if (altText is { Length: > 200 }) throw new PiranhaCommerceValidationException("altText", "Alt text can be at most 200 characters.");
        var existing = await db.Set<ProductImage>().Where(i => i.ProductId == productId).Select(i => i.Position).ToListAsync(ct);
        if (existing.Count >= opts.MaxPerProduct) throw new PiranhaCommerceValidationException("file", $"A product can have at most {opts.MaxPerProduct} images.");

        // Read at most one byte more than allowed, so an oversized upload is refused without holding all of it.
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await content.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > opts.MaxBytes) throw new PiranhaCommerceValidationException("file", $"An image can be at most {opts.MaxBytes / (1024 * 1024d):0.#} MB.");
            buffer.Write(chunk, 0, read);
        }
        var bytes = buffer.ToArray();

        // The type comes from the file's own bytes, never from its name or what the browser claims (SVG is refused: it can carry script).
        var type = Sniff(bytes) ?? throw new PiranhaCommerceValidationException("file", "Upload a JPEG, PNG, WebP or GIF image.");

        int? width = null, height = null;
        var sizes = new List<(int Size, ProcessedImage Image)>();
        if (processor is not null)
        {
            var info = await processor.ReadSizeAsync(new MemoryStream(bytes), ct) ?? throw new PiranhaCommerceValidationException("file", "That file is not an image that can be read.");
            (width, height) = info;
            foreach (var s in opts.SizeList().Where(s => s < Math.Max(info.Width, info.Height)))
                if (await processor.ResizeAsync(new MemoryStream(bytes), s, s, ct) is { } made) sizes.Add((s, made));
        }

        var image = new ProductImage
        {
            ProductId = productId, ContentType = type, FileName = CleanName(fileName), SizeBytes = bytes.Length, Width = width, Height = height,
            AltText = string.IsNullOrWhiteSpace(altText) ? null : altText.Trim(), Position = existing.Count == 0 ? 0 : existing.Max() + 1,
            Sizes = string.Join(',', sizes.Select(s => s.Size)), SizeContentType = sizes.Count > 0 ? sizes[0].Image.ContentType : null, CreatedUtc = DateTimeOffset.UtcNow,
        };
        var folder = Folder(productId, image.Id);
        try
        {
            await store.SaveAsync(folder + "/original", new MemoryStream(bytes), ct);
            foreach (var (size, made) in sizes) await store.SaveAsync($"{folder}/w{size}", new MemoryStream(made.Bytes), ct);
            db.Add(image);
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            db.ChangeTracker.Clear();
            try { await store.DeleteFolderAsync(folder, CancellationToken.None); } catch { /* the original failure is the one to report */ }
            throw;
        }
        return ToDto(image);
    }

    public async Task<ProductImageDto?> UpdateAsync(Guid productId, Guid imageId, ProductImageInput input, CancellationToken ct = default)
    {
        ModelValidator.ValidateOrThrow(input);
        var image = await db.Set<ProductImage>().FirstOrDefaultAsync(i => i.Id == imageId && i.ProductId == productId, ct);
        if (image is null) return null;
        image.AltText = string.IsNullOrWhiteSpace(input.AltText) ? null : input.AltText.Trim();
        await db.SaveChangesAsync(ct);
        return ToDto(image);
    }

    public async Task<ProductImagesDto?> ReorderAsync(Guid productId, IReadOnlyCollection<Guid> imageIds, CancellationToken ct = default)
    {
        if (!await db.Set<Product>().AnyAsync(p => p.Id == productId, ct)) return null;
        var images = await db.Set<ProductImage>().Where(i => i.ProductId == productId).ToListAsync(ct);
        var wanted = imageIds.ToList();
        if (wanted.Count != images.Count || wanted.Distinct().Count() != wanted.Count || images.Any(i => !wanted.Contains(i.Id)))
            throw new PiranhaCommerceValidationException("imageIds", "List every image of this product exactly once.");
        for (var i = 0; i < wanted.Count; i++) images.Single(x => x.Id == wanted[i]).Position = i;
        await db.SaveChangesAsync(ct);
        return await ListAsync(productId, ct);
    }

    public async Task<bool> DeleteAsync(Guid productId, Guid imageId, CancellationToken ct = default)
    {
        var image = await db.Set<ProductImage>().FirstOrDefaultAsync(i => i.Id == imageId && i.ProductId == productId, ct);
        if (image is null) return false;
        var removed = await db.DeleteTrackedAsync<ProductImage>(i => i.Id == imageId, ct) > 0;
        // The row goes first: a failure here leaves a stray file, never a picture that points at nothing.
        if (removed) await store.DeleteFolderAsync(Folder(productId, imageId), ct);
        return removed;
    }

    public async Task<ImageFile?> OpenAsync(Guid imageId, int? width, CancellationToken ct = default)
    {
        var image = await db.Set<ProductImage>().AsNoTracking().FirstOrDefaultAsync(i => i.Id == imageId, ct);
        if (image is null) return null;
        var made = image.Sizes.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).Order().ToList();
        var chosen = width is { } w ? made.Where(s => s >= w).Select(s => (int?)s).FirstOrDefault() : null;
        var key = Folder(image.ProductId, image.Id) + (chosen is { } c ? $"/w{c}" : "/original");
        var stream = await store.OpenAsync(key, ct);
        return stream is null ? null : new ImageFile(stream, chosen is null ? image.ContentType : image.SizeContentType ?? image.ContentType, $"\"{image.Id:N}-{chosen?.ToString() ?? "o"}\"");
    }

    private static ProductImageDto ToDto(ProductImage i) => new(
        i.Id, i.ProductId, UrlPrefix + i.Id, i.AltText, i.FileName, i.ContentType, i.SizeBytes, i.Width, i.Height, i.Position,
        i.Sizes.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList());

    private static string? CleanName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        var clean = new string(Path.GetFileName(name.Trim()).Where(c => !char.IsControl(c)).ToArray());
        return clean.Length == 0 ? null : clean.Length > 200 ? clean[..200] : clean;
    }

    /// <summary>JPEG, PNG, GIF or WebP by their opening bytes; null for anything else.</summary>
    internal static string? Sniff(byte[] b) => ImageTypes.Sniff(b);
}
