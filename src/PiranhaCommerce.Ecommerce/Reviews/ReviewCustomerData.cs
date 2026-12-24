using Microsoft.EntityFrameworkCore;
using PiranhaCommerce.Core.Files;
using PiranhaCommerce.Customers;
using PiranhaCommerce.Data;

namespace PiranhaCommerce.Ecommerce;

/// <summary>The reviews part of an export and an erasure: the person's reviews are listed, and deleted on erasure (a rating cannot stand without its author).</summary>
internal sealed class ReviewCustomerData(PiranhaCommerceDbContext db, IFileStore store) : ICustomerDataContributor
{
    public string Name => "reviews";

    public Task<IReadOnlyList<string>> CheckErasureAsync(CustomerSubject subject, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>([]);

    public async Task<object?> ExportAsync(CustomerSubject subject, CancellationToken ct = default)
    {
        var reviews = await db.Set<ProductReview>().AsNoTracking().Where(r => r.CustomerId == subject.CustomerId).OrderBy(r => r.CreatedUtc)
            .Select(r => new { r.ProductId, r.DisplayName, r.Rating, r.Title, r.Body, Status = r.Status.ToString(), r.VerifiedPurchase, r.CreatedUtc, r.Reply, r.RepliedUtc }).ToListAsync(ct);
        var votes = await db.Set<ReviewHelpfulVote>().AsNoTracking().Where(v => v.CustomerId == subject.CustomerId).OrderBy(v => v.CreatedUtc)
            .Select(v => new { v.ReviewId, v.CreatedUtc }).ToListAsync(ct);
        var photos = await db.Set<ReviewPhoto>().AsNoTracking().Where(p => db.Set<ProductReview>().Any(r => r.Id == p.ReviewId && r.CustomerId == subject.CustomerId))
            .OrderBy(p => p.CreatedUtc).Select(p => new { p.ReviewId, p.FileName, p.ContentType, p.SizeBytes, p.CreatedUtc }).ToListAsync(ct);
        return reviews.Count == 0 && votes.Count == 0 ? null : new { Reviews = reviews, HelpfulVotes = votes, Photos = photos };
    }

    public async Task<int> EraseAsync(CustomerSubject subject, CancellationToken ct = default)
    {
        var withPhotos = await db.Set<ReviewPhoto>().Where(p => db.Set<ProductReview>().Any(r => r.Id == p.ReviewId && r.CustomerId == subject.CustomerId)).Select(p => p.ReviewId).Distinct().ToListAsync(ct);
        var n = await db.Set<ReviewHelpfulVote>().Where(v => v.CustomerId == subject.CustomerId).ExecuteDeleteAsync(ct)
            + await db.Set<ProductReview>().Where(r => r.CustomerId == subject.CustomerId).ExecuteDeleteAsync(ct);
        foreach (var id in withPhotos) await store.DeleteFolderAsync($"reviews/{id}", ct); // the photos are the person's too
        return n;
    }
}
