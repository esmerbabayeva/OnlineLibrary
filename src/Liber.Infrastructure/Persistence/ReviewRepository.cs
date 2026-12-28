using Liber.Application.Common;
using Liber.Application.Reviews;
using Liber.Domain.Common;
using Liber.Domain.Community;
using Microsoft.EntityFrameworkCore;

namespace Liber.Infrastructure.Persistence;

internal sealed class ReviewRepository(LiberDbContext db) : IReviewRepository
{
    public Task<PagedResult<ReviewItem>> SearchPublicAsync(Guid bookId, ReviewListQuery query, CancellationToken ct) =>
        db.Reviews.AsNoTracking().Where(r => r.BookId == bookId && !r.IsHidden && r.Text != null)
            .OrderByDescending(r => r.CreatedUtc).ThenBy(r => r.Id)
            .Select(r => new ReviewItem(r.Id, new Reviewer(r.User.FullName, r.User.AvatarKey), r.Rating, r.Text!, r.CreatedUtc))
            .ToPageAsync(query, ct);

    public Task<PagedResult<ManagedReviewListItem>> SearchAllAsync(ManagedReviewListQuery query, CancellationToken ct)
    {
        // Reading the book's own column leaves out the reviews of deleted books.
        var reviews = db.Reviews.AsNoTracking().Where(r => !r.Book.IsDeleted);
        if (query.Rating is { } rating) reviews = reviews.Where(r => r.Rating == rating);
        if (query.IsHidden is { } isHidden) reviews = reviews.Where(r => r.IsHidden == isHidden);
        if (query.Search.NullIfBlank() is { } search)
        {
            var title = SearchText.Fold(search);
            reviews = reviews.Where(r => r.Text!.Contains(search) || r.User.FullName.Contains(search) || r.Book.SearchTitle.Contains(title));
        }

        return reviews.OrderByDescending(r => r.CreatedUtc).ThenBy(r => r.Id)
            .Select(r => new ManagedReviewListItem(
                r.Id, new Reviewer(r.User.FullName, r.User.AvatarKey), new ReviewedBookRef(r.Book.Slug, r.Book.Title, r.Book.CoverKey),
                r.Rating, r.Text, r.IsHidden, r.CreatedUtc))
            .ToPageAsync(query, ct);
    }

    public Task<Review?> FindAsync(Guid id, CancellationToken ct) => db.Reviews.SingleOrDefaultAsync(r => r.Id == id, ct);

    public Task<Review?> FindOwnAsync(Guid bookId, Guid userId, CancellationToken ct) =>
        db.Reviews.SingleOrDefaultAsync(r => r.BookId == bookId && r.UserId == userId, ct);

    public void Add(Review review) => db.Reviews.Add(review);

    public async Task ChangeRatingAsync(Guid bookId, RatingChange change, CancellationToken ct)
    {
        if (change == default) return;
        await db.BookStats.Where(s => s.BookId == bookId).ExecuteUpdateAsync(set => set
            .SetProperty(s => s.RatingCount, s => s.RatingCount + change.Count)
            .SetProperty(s => s.RatingSum, s => s.RatingSum + change.Sum), ct);
    }
}
