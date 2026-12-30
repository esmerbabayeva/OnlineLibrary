using Liber.Application.Books;
using Liber.Application.Recommendations;
using Liber.Domain.Catalog;
using Liber.Domain.Community;
using Microsoft.EntityFrameworkCore;

namespace Liber.Infrastructure.Persistence;

internal sealed class RecommendationRepository(LiberDbContext db) : IRecommendationRepository
{
    private const int LikedRating = 4;
    private const int DislikedRating = 2;

    private IQueryable<Book> PublicBooks => db.Books.AsNoTracking().Where(Book.IsPublic);

    public async Task<IReadOnlyList<BookListItem>> GetSimilarAsync(Guid bookId, int count, CancellationToken ct)
    {
        var book = db.Books.Where(b => b.Id == bookId);
        return await PublicBooks.Where(b => b.Id != bookId)
            .Select(b => new
            {
                Book = b,
                SameAuthor = b.Authors.Any(l => book.Any(x => x.Authors.Any(own => own.AuthorId == l.AuthorId))),
                SameCategory = book.Any(x => x.CategoryId == b.CategoryId),
                SameLanguage = book.Any(x => x.LanguageCode == b.LanguageCode)
            })
            .Where(x => x.SameAuthor || x.SameCategory)
            .OrderByDescending(x => (x.SameAuthor ? 4 : 0) + (x.SameCategory ? 2 : 0) + (x.SameLanguage ? 1 : 0))
            .ThenByDescending(x => x.Book.Stats.RatingScore).ThenByDescending(x => x.Book.Stats.DownloadCount).ThenBy(x => x.Book.Id)
            .Select(x => x.Book).Take(count).ToListItems().ToListAsync(ct);
    }

    public async Task<bool> KnowsReaderAsync(Guid userId, CancellationToken ct) =>
        await Interests(userId).AnyAsync(ct) || await Liked(userId).AnyAsync(ct);

    public async Task<IReadOnlyList<BookListItem>> GetForReaderAsync(Guid userId, int count, CancellationToken ct)
    {
        var (interests, liked) = (Interests(userId), Liked(userId));
        return await PublicBooks
            .Where(b => b.UploadedById != userId
                && !db.UserBooks.Any(u => u.UserId == userId && u.BookId == b.Id)
                && !db.Favorites.Any(f => f.UserId == userId && f.BookId == b.Id)
                && !db.BookDownloads.Any(d => d.UserId == userId && d.BookId == b.Id)
                && !db.Reviews.Any(r => r.UserId == userId && r.BookId == b.Id))
            .Select(b => new
            {
                Book = b,
                IsInterest = interests.Any(i => i.CategoryId == b.CategoryId),
                IsLikedAuthor = b.Authors.Any(l => liked.Any(x => x.Authors.Any(own => own.AuthorId == l.AuthorId))),
                IsLikedCategory = liked.Any(x => x.CategoryId == b.CategoryId)
            })
            .Where(x => x.IsInterest || x.IsLikedAuthor || x.IsLikedCategory)
            .OrderByDescending(x => (x.IsInterest ? 3 : 0) + (x.IsLikedAuthor ? 3 : 0) + (x.IsLikedCategory ? 2 : 0))
            .ThenByDescending(x => x.Book.Stats.RatingScore).ThenByDescending(x => x.Book.Stats.DownloadCount).ThenBy(x => x.Book.Id)
            .Select(x => x.Book).Take(count).ToListItems().ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Guid>> GetInterestsAsync(Guid userId, CancellationToken ct) =>
        await Interests(userId).Select(i => i.CategoryId).ToListAsync(ct);

    public async Task<bool> CategoriesExistAsync(IReadOnlyCollection<Guid> categoryIds, CancellationToken ct) =>
        await db.Categories.CountAsync(c => categoryIds.Contains(c.Id), ct) == categoryIds.Count;

    public Task<List<UserInterest>> FindInterestsAsync(Guid userId, CancellationToken ct) =>
        db.UserInterests.Where(i => i.UserId == userId).ToListAsync(ct);

    public void Add(UserInterest interest) => db.UserInterests.Add(interest);

    public void Remove(UserInterest interest) => db.UserInterests.Remove(interest);

    /// <summary>A deleted category is no longer an interest.</summary>
    private IQueryable<UserInterest> Interests(Guid userId) =>
        db.UserInterests.Where(i => i.UserId == userId && db.Categories.Any(c => c.Id == i.CategoryId));

    /// <summary>What the reader keeps, reads or rates well, except the books they rated badly.</summary>
    private IQueryable<Book> Liked(Guid userId) => db.Books.Where(b =>
        db.Reviews.Any(r => r.UserId == userId && r.BookId == b.Id && r.Rating >= LikedRating)
        || (!db.Reviews.Any(r => r.UserId == userId && r.BookId == b.Id && r.Rating <= DislikedRating)
            && (db.Favorites.Any(f => f.UserId == userId && f.BookId == b.Id)
                || db.UserBooks.Any(u => u.UserId == userId && u.BookId == b.Id && u.Shelf != null))));
}
