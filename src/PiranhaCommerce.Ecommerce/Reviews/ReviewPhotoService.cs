using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PiranhaCommerce.Catalog;
using PiranhaCommerce.Core.Files;
using PiranhaCommerce.Core.Validation;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

internal sealed class ReviewPhotoService(PiranhaCommerceDbContext db, IFileStore store, IOptions<ImageOptions> imageOptions, IOptions<EcommerceOptions> options, IImageProcessor? processor = null) : IReviewPhotoService
{
    /// <summary>The longest side kept of what a shopper uploads, when an image processor can re-make it.</summary>
    private const int KeptSide = 2000;

    private static string Folder(Guid reviewId, Guid photoId) => $"reviews/{reviewId}/{photoId}";

    public async Task<ReviewPhotoDto?> AddAsync(Guid customerId, Guid reviewId, Stream content, string? fileName, CancellationToken ct = default)
    {
        var review = await db.Set<ProductReview>().FirstOrDefaultAsync(r => r.Id == reviewId && r.CustomerId == customerId, ct);
        if (review is null) return null;
        var max = options.Value.MaxReviewPhotos;
        if (max <= 0) throw new PiranhaCommerceValidationException("file", "This shop does not take photos with reviews.");
        if (await db.Set<ReviewPhoto>().CountAsync(p => p.ReviewId == reviewId, ct) >= max) throw new PiranhaCommerceValidationException("file", $"A review can have at most {max} photos.");

        var limit = imageOptions.Value.MaxBytes;
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await content.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > limit) throw new PiranhaCommerceValidationException("file", $"A photo can be at most {limit / (1024 * 1024d):0.#} MB.");
            buffer.Write(chunk, 0, read);
        }
        var bytes = buffer.ToArray();
        var type = ImageTypes.Sniff(bytes) ?? throw new PiranhaCommerceValidationException("file", "Upload a JPEG, PNG, WebP or GIF photo.");

        int? width = null, height = null;
        var sizes = new List<(int Size, ProcessedImage Image)>();
        if (processor is not null)
        {
            var info = await processor.ReadSizeAsync(new MemoryStream(bytes), ct) ?? throw new PiranhaCommerceValidationException("file", "That file is not a photo that can be read.");
            // Re-made rather than kept as sent: it drops what a phone writes into a photo (often where it was taken) and turns it upright.
            var kept = await processor.ResizeAsync(new MemoryStream(bytes), KeptSide, KeptSide, ct) ?? throw new PiranhaCommerceValidationException("file", "That file is not a photo that can be read.");
            bytes = kept.Bytes; type = kept.ContentType; width = kept.Width; height = kept.Height;
            foreach (var s in imageOptions.Value.SizeList().Where(s => s < Math.Max(kept.Width, kept.Height)))
                if (await processor.ResizeAsync(new MemoryStream(bytes), s, s, ct) is { } made) sizes.Add((s, made));
        }

        var photo = new ReviewPhoto
        {
            ReviewId = reviewId, ContentType = type, FileName = CleanName(fileName), SizeBytes = bytes.Length, Width = width, Height = height,
            Sizes = string.Join(',', sizes.Select(s => s.Size)), SizeContentType = sizes.Count > 0 ? sizes[0].Image.ContentType : null,
        };
        var folder = Folder(reviewId, photo.Id);
        try
        {
            await store.SaveAsync(folder + "/original", new MemoryStream(bytes), ct);
            foreach (var (size, made) in sizes) await store.SaveAsync($"{folder}/w{size}", new MemoryStream(made.Bytes), ct);
            db.Add(photo);
            BackToWaiting(review);
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            db.ChangeTracker.Clear();
            try { await store.DeleteFolderAsync(folder, CancellationToken.None); } catch { /* the original failure is the one to report */ }
            throw;
        }
        return ToDto(photo);
    }

    private void BackToWaiting(ProductReview review)
    {
        if (!options.Value.ReviewsNeedApproval) return;
        review.Status = ReviewStatus.Pending; review.ModeratedUtc = null; review.ModeratedBy = null; review.UpdatedUtc = DateTimeOffset.UtcNow;
    }

    public async Task<bool> DeleteOwnAsync(Guid customerId, Guid reviewId, Guid photoId, CancellationToken ct = default)
    {
        var review = await db.Set<ProductReview>().FirstOrDefaultAsync(r => r.Id == reviewId && r.CustomerId == customerId, ct);
        if (review is null || !await RemoveAsync(reviewId, photoId, ct)) return false;
        // Taking a photo off needs no second look, so the review keeps its state.
        return true;
    }

    public Task<bool> DeleteAsync(Guid reviewId, Guid photoId, CancellationToken ct = default) => RemoveAsync(reviewId, photoId, ct);

    private async Task<bool> RemoveAsync(Guid reviewId, Guid photoId, CancellationToken ct)
    {
        var removed = await db.Set<ReviewPhoto>().Where(p => p.Id == photoId && p.ReviewId == reviewId).ExecuteDeleteAsync(ct) > 0;
        if (removed) await store.DeleteFolderAsync(Folder(reviewId, photoId), ct); // the row goes first: a failure leaves a stray file, never a photo that points at nothing
        return removed;
    }

    public Task<ImageFile?> OpenPublicAsync(Guid photoId, int? width, CancellationToken ct = default) =>
        OpenAsync(db.Set<ReviewPhoto>().AsNoTracking().Where(p => p.Id == photoId && db.Set<ProductReview>().Any(r => r.Id == p.ReviewId && r.Status == ReviewStatus.Approved
            && db.Set<ProductListing>().Any(l => l.ProductId == r.ProductId && l.Published))), width, ct);

    public Task<ImageFile?> OpenOwnAsync(Guid customerId, Guid photoId, int? width, CancellationToken ct = default) =>
        OpenAsync(db.Set<ReviewPhoto>().AsNoTracking().Where(p => p.Id == photoId && db.Set<ProductReview>().Any(r => r.Id == p.ReviewId && r.CustomerId == customerId)), width, ct);

    public Task<ImageFile?> OpenAnyAsync(Guid photoId, int? width, CancellationToken ct = default) =>
        OpenAsync(db.Set<ReviewPhoto>().AsNoTracking().Where(p => p.Id == photoId), width, ct);

    private async Task<ImageFile?> OpenAsync(IQueryable<ReviewPhoto> query, int? width, CancellationToken ct)
    {
        var photo = await query.FirstOrDefaultAsync(ct);
        if (photo is null) return null;
        var made = photo.Sizes.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).Order().ToList();
        var chosen = width is { } w ? made.Where(s => s >= w).Select(s => (int?)s).FirstOrDefault() : null;
        var stream = await store.OpenAsync(Folder(photo.ReviewId, photo.Id) + (chosen is { } c ? $"/w{c}" : "/original"), ct);
        return stream is null ? null : new ImageFile(stream, chosen is null ? photo.ContentType : photo.SizeContentType ?? photo.ContentType, $"\"{photo.Id:N}-{chosen?.ToString() ?? "o"}\"");
    }

    public static ReviewPhotoDto ToDto(ReviewPhoto p) => new(p.Id, ReviewPhotoUrls.Prefix + p.Id, p.Width, p.Height);

    private static string? CleanName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        var clean = new string(Path.GetFileName(name.Trim()).Where(c => !char.IsControl(c)).ToArray());
        return clean.Length == 0 ? null : clean.Length > 200 ? clean[..200] : clean;
    }
}
