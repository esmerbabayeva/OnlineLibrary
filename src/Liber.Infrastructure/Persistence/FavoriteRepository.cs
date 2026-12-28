using Liber.Application.Books;
using Liber.Application.Common;
using Liber.Application.Favorites;
using Liber.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Liber.Infrastructure.Persistence;

internal sealed class FavoriteRepository(LiberDbContext db) : IFavoriteRepository
{
    public Task<PagedResult<BookListItem>> SearchAsync(Guid userId, FavoriteListQuery query, CancellationToken ct) =>
        db.Books.AsNoTracking().Where(Book.IsPublic).MatchWords(query.Search)
            .Join(db.Favorites.Where(f => f.UserId == userId), b => b.Id, f => f.BookId, (book, favorite) => new { book, favorite.CreatedUtc })
            .OrderByDescending(x => x.CreatedUtc).ThenBy(x => x.book.Id)
            .Select(x => x.book)
            .ToListItems()
            .ToPageAsync(query, ct);

    public Task<bool> ExistsAsync(Guid userId, Guid bookId, CancellationToken ct) =>
        db.Favorites.AnyAsync(f => f.UserId == userId && f.BookId == bookId, ct);

    public Task AddAsync(Guid userId, Guid bookId, DateTime utcNow, CancellationToken ct) => db.Database.ExecuteSqlAsync($"""
        INSERT INTO Favorites (UserId, BookId, CreatedUtc)
        SELECT {userId}, {bookId}, {utcNow}
        WHERE NOT EXISTS (SELECT 1 FROM Favorites WITH (UPDLOCK, HOLDLOCK) WHERE UserId = {userId} AND BookId = {bookId})
        """, ct);

    public Task RemoveAsync(Guid userId, Guid bookId, CancellationToken ct) =>
        db.Favorites.Where(f => f.UserId == userId && f.BookId == bookId).ExecuteDeleteAsync(ct);
}
