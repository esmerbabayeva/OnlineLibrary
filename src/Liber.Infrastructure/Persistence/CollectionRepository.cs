using Liber.Application.Collections;
using Liber.Application.Common;
using Liber.Domain.Catalog;
using Liber.Domain.Common;
using Liber.Domain.Community;
using Microsoft.EntityFrameworkCore;

namespace Liber.Infrastructure.Persistence;

internal sealed class CollectionRepository(LiberDbContext db) : ICollectionRepository
{
    private const int CoversOnCard = 4;

    private IQueryable<Book> PublicBooks => db.Books.Where(Book.IsPublic);

    public Task<PagedResult<CollectionListItem>> SearchPublicAsync(CollectionListQuery query, CancellationToken ct)
    {
        var visible = PublicBooks;
        return ToPageAsync(db.Collections.Where(c => c.IsPublic && c.Books.Any(l => visible.Any(b => b.Id == l.BookId))), query, ct);
    }

    public Task<PagedResult<CollectionListItem>> SearchOwnAsync(Guid ownerId, CollectionListQuery query, CancellationToken ct) =>
        ToPageAsync(db.Collections.Where(c => c.OwnerId == ownerId), query, ct);

    public async Task<CollectionDetails?> GetAsync(string slug, Guid? readerId, CancellationToken ct)
    {
        var collection = await db.Collections.AsNoTracking()
            .Where(c => c.Slug == slug && (c.IsPublic || c.OwnerId == readerId))
            .Select(c => new { c.Id, c.Slug, c.Title, c.Description, c.IsPublic, c.OwnerId, Owner = c.Owner.FullName, c.CreatedUtc, c.UpdatedUtc })
            .SingleOrDefaultAsync(ct);
        if (collection is null) return null;

        var books = await db.CollectionBooks.Where(l => l.CollectionId == collection.Id)
            .Join(PublicBooks, l => l.BookId, b => b.Id, (link, book) => new { link.SortOrder, book })
            .OrderBy(x => x.SortOrder).ThenBy(x => x.book.Id)
            .Select(x => x.book).AsNoTracking().ToListItems().ToListAsync(ct);
        return new CollectionDetails(
            collection.Id, collection.Slug, collection.Title, collection.Description, collection.Owner, collection.IsPublic,
            collection.OwnerId == readerId, collection.UpdatedUtc ?? collection.CreatedUtc, books);
    }

    public async Task<IReadOnlyList<CollectionChoice>> ListChoicesAsync(Guid ownerId, Guid bookId, CancellationToken ct) =>
        await db.Collections.Where(c => c.OwnerId == ownerId)
            .OrderByDescending(c => c.UpdatedUtc ?? c.CreatedUtc).ThenBy(c => c.Id)
            .Select(c => new CollectionChoice(c.Id, c.Slug, c.Title, c.IsPublic, c.Books.Any(l => l.BookId == bookId)))
            .ToListAsync(ct);

    public Task<int> CountAsync(Guid ownerId, CancellationToken ct) => db.Collections.CountAsync(c => c.OwnerId == ownerId, ct);

    public Task<Collection?> FindOwnAsync(Guid ownerId, Guid id, CancellationToken ct) =>
        db.Collections.Include(c => c.Books).SingleOrDefaultAsync(c => c.Id == id && c.OwnerId == ownerId, ct);

    public async Task<IReadOnlyCollection<string>> SlugsStartingWithAsync(string slug, CancellationToken ct) =>
        await db.Collections.Where(c => c.Slug.StartsWith(slug)).Select(c => c.Slug).ToHashSetAsync(ct);

    public void Add(Collection collection) => db.Collections.Add(collection);

    public async Task<bool> RemoveAsync(Guid ownerId, Guid id, CancellationToken ct) =>
        await db.Collections.Where(c => c.Id == id && c.OwnerId == ownerId).ExecuteDeleteAsync(ct) > 0;

    private Task<PagedResult<CollectionListItem>> ToPageAsync(IQueryable<Collection> collections, CollectionListQuery query, CancellationToken ct)
    {
        foreach (var word in SearchText.Words(query.Search)) collections = collections.Where(c => c.SearchTitle.Contains(word));

        var visible = PublicBooks;
        return collections.AsNoTracking()
            .OrderByDescending(c => c.UpdatedUtc ?? c.CreatedUtc).ThenBy(c => c.Id)
            .Select(c => new CollectionListItem(
                c.Id, c.Slug, c.Title, c.Description, c.Owner.FullName, c.IsPublic,
                c.Books.Count(l => visible.Any(b => b.Id == l.BookId)),
                c.Books.Where(l => visible.Any(b => b.Id == l.BookId))
                    .OrderBy(l => l.SortOrder).ThenBy(l => l.BookId).Take(CoversOnCard).Select(l => l.Book.CoverKey).ToList()))
            .ToPageAsync(query, ct);
    }
}
