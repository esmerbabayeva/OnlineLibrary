using System.Linq.Expressions;
using Liber.Application.Authors;
using Liber.Application.Common;
using Liber.Domain.Catalog;
using Liber.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Liber.Infrastructure.Persistence;

internal sealed class AuthorRepository(LiberDbContext db) : IAuthorRepository
{
    private IQueryable<Author> PublicAuthors => db.Authors.Where(a => a.IsApproved);

    public Task<PagedResult<AuthorListItem>> SearchAsync(AuthorListQuery query, bool publicOnly, CancellationToken ct) =>
        SearchAsync(publicOnly ? PublicAuthors : db.Authors, query, publicOnly, ct);

    public Task<PagedResult<AuthorListItem>> SearchFollowedAsync(Guid userId, AuthorListQuery query, CancellationToken ct) =>
        SearchAsync(PublicAuthors.Where(a => db.AuthorFollows.Any(f => f.UserId == userId && f.AuthorId == a.Id)), query, publicOnly: true, ct);

    private Task<PagedResult<AuthorListItem>> SearchAsync(IQueryable<Author> authors, AuthorListQuery query, bool publicOnly, CancellationToken ct)
    {
        authors = authors.AsNoTracking();
        foreach (var word in SearchText.Words(query.Search))
            authors = authors.Where(a => a.SearchName.Contains(word));

        var books = publicOnly ? db.Books.Where(Book.IsPublic) : db.Books;
        var rows = authors.Select(a => new
        {
            Author = a,
            BookCount = books.Count(b => b.Authors.Any(l => l.AuthorId == a.Id))
        });

        rows = query.Sort switch
        {
            AuthorSort.Books => rows.OrderByDescending(r => r.BookCount).ThenBy(r => r.Author.SearchName).ThenBy(r => r.Author.Id),
            AuthorSort.Newest => rows.OrderByDescending(r => r.Author.CreatedUtc).ThenBy(r => r.Author.Id),
            _ => rows.OrderBy(r => r.Author.SearchName).ThenBy(r => r.Author.Id)
        };

        return rows
            .Select(r => new AuthorListItem(
                r.Author.Id, r.Author.Slug, r.Author.FullName, r.Author.PhotoKey, r.Author.CountryCode,
                r.Author.BirthYear, r.Author.DeathYear, r.Author.IsApproved, r.BookCount))
            .ToPageAsync(query, ct);
    }

    public Task<AuthorDto?> GetBySlugAsync(string slug, CancellationToken ct) =>
        GetAsync(a => a.Slug == slug && a.IsApproved, db.Books.Where(Book.IsPublic), ct);

    public Task<AuthorDto?> GetByIdAsync(Guid id, CancellationToken ct) => GetAsync(a => a.Id == id, db.Books, ct);

    public Task<bool> IsPublicAsync(Guid id, CancellationToken ct) => PublicAuthors.AnyAsync(a => a.Id == id, ct);

    public Task<Author?> FindAsync(Guid id, CancellationToken ct) => db.Authors.SingleOrDefaultAsync(a => a.Id == id, ct);

    public async Task<bool> AllExistAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        await db.Authors.CountAsync(a => ids.Contains(a.Id), ct) == ids.Count;

    public async Task<bool> AllSelectableAsync(
        IReadOnlyCollection<Guid> ids, IReadOnlyCollection<Guid> alreadyLinked, CancellationToken ct) =>
        await db.Authors.CountAsync(a => ids.Contains(a.Id) && (a.IsApproved || alreadyLinked.Contains(a.Id)), ct) == ids.Count;

    public async Task<Guid?> FindIdByNameAsync(string searchName, CancellationToken ct) =>
        await db.Authors.Where(a => a.SearchName == searchName).OrderByDescending(a => a.IsApproved).ThenBy(a => a.CreatedUtc)
            .Select(a => (Guid?)a.Id).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Author>> FindSuggestionsAsync(IReadOnlyCollection<Guid> ids, bool unusedOnly, CancellationToken ct) =>
        await db.Authors.Where(a => ids.Contains(a.Id) && !a.IsApproved)
            .Where(a => !unusedOnly || !db.Books.Any(b => b.Authors.Any(l => l.AuthorId == a.Id)))
            .ToListAsync(ct);

    public Task<bool> HasBooksAsync(Guid id, CancellationToken ct) =>
        db.Books.AnyAsync(b => b.Authors.Any(l => l.AuthorId == id), ct);

    public async Task<IReadOnlyCollection<string>> SlugsStartingWithAsync(string slug, CancellationToken ct) =>
        await db.Authors.Where(a => a.Slug.StartsWith(slug)).Select(a => a.Slug).ToHashSetAsync(ct);

    public void Add(Author author) => db.Authors.Add(author);

    private Task<AuthorDto?> GetAsync(Expression<Func<Author, bool>> match, IQueryable<Book> countedBooks, CancellationToken ct) =>
        db.Authors.AsNoTracking().Where(match)
            .Select(a => new AuthorDto(
                a.Id, a.Slug, a.FullName, a.BioAz, a.BioEn, a.PhotoKey, a.CountryCode,
                a.BirthYear, a.BirthMonth, a.BirthDay, a.DeathYear, a.DeathMonth, a.DeathDay,
                countedBooks.Count(b => b.Authors.Any(l => l.AuthorId == a.Id)), a.RowVersion))
            .SingleOrDefaultAsync(ct);
}
