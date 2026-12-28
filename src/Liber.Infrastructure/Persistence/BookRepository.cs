using Liber.Application.Authors;
using Liber.Application.Books;
using Liber.Application.Categories;
using Liber.Application.Common;
using Liber.Application.Uploads;
using Liber.Domain.Catalog;
using Liber.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Liber.Infrastructure.Persistence;

internal sealed class BookRepository(LiberDbContext db) : IBookRepository
{
    private IQueryable<Book> PublicBooks => db.Books.AsNoTracking().Where(Book.IsPublic);

    public Task<PagedResult<BookListItem>> SearchPublicAsync(BookListQuery query, CancellationToken ct)
    {
        var books = MatchWords(PublicBooks, query.Search);
        if (query.Category is not null) books = books.Where(b => b.Category.Slug == query.Category);
        if (query.Author is not null) books = books.Where(b => b.Authors.Any(l => l.Author.Slug == query.Author));
        if (query.Language is not null) books = books.Where(b => b.LanguageCode == query.Language);
        if (query.YearFrom is { } from) books = books.Where(b => b.PublishedYear >= from);
        if (query.YearTo is { } to) books = books.Where(b => b.PublishedYear <= to);

        var sorted = query.Sort switch
        {
            BookSort.Rating => books.OrderByDescending(b => b.RatingScore).ThenByDescending(b => b.RatingCount),
            BookSort.Downloads => books.OrderByDescending(b => b.DownloadCount).ThenByDescending(b => b.RatingScore),
            BookSort.Title => books.OrderBy(b => b.SearchTitle),
            _ => books.OrderByDescending(b => b.ApprovedUtc)
        };

        return sorted.ThenBy(b => b.Id)
            .Select(b => new BookListItem(
                b.Id, b.Slug, b.Title,
                b.Authors.OrderBy(l => l.SortOrder).Select(l => new AuthorRef(l.Author.Id, l.Author.Slug, l.Author.FullName)).ToList(),
                b.CoverKey, new CategoryRef(b.Category.Slug, b.Category.NameAz, b.Category.NameEn),
                b.LanguageCode, b.PublishedYear, b.RatingAverage, b.RatingCount, b.DownloadCount))
            .ToPageAsync(query, ct);
    }

    public Task<BookDetails?> GetPublicAsync(string slug, CancellationToken ct) =>
        PublicBooks.Where(b => b.Slug == slug)
            .Select(b => new BookDetails(
                b.Id, b.Slug, b.Title, b.Description,
                b.Authors.OrderBy(l => l.SortOrder).Select(l => new AuthorRef(l.Author.Id, l.Author.Slug, l.Author.FullName)).ToList(),
                b.CoverKey, new CategoryRef(b.Category.Slug, b.Category.NameAz, b.Category.NameEn),
                b.LanguageCode, b.PublishedYear, b.PageCount, b.PdfSizeBytes,
                b.RatingAverage, b.RatingCount, b.DownloadCount, b.UploadedBy.FullName, b.ApprovedUtc!.Value))
            .SingleOrDefaultAsync(ct);

    public async Task<BookFilters> GetFiltersAsync(CancellationToken ct)
    {
        var languages = await PublicBooks.Select(b => b.LanguageCode).Distinct().OrderBy(code => code).ToListAsync(ct);
        var years = await PublicBooks.GroupBy(_ => 1)
            .Select(g => new { Min = g.Min(b => b.PublishedYear), Max = g.Max(b => b.PublishedYear) })
            .SingleOrDefaultAsync(ct);
        return new BookFilters(languages, years?.Min, years?.Max);
    }

    public Task<PagedResult<ManagedBookListItem>> SearchAllAsync(ManagedBookListQuery query, CancellationToken ct)
    {
        var books = MatchWords(db.Books.AsNoTracking(), query.Search);
        if (query.Category is not null) books = books.Where(b => b.Category.Slug == query.Category);
        if (query.Status is { } status) books = books.Where(b => b.Status == status);

        var sorted = query.Sort is ManagedBookSort.Oldest
            ? books.OrderBy(b => b.CreatedUtc)
            : books.OrderByDescending(b => b.CreatedUtc);
        return sorted.ThenBy(b => b.Id)
            .Select(b => new ManagedBookListItem(
                b.Id, b.Slug, b.Title,
                b.Authors.OrderBy(l => l.SortOrder).Select(l => new AuthorRef(l.Author.Id, l.Author.Slug, l.Author.FullName)).ToList(),
                b.CoverKey, new CategoryRef(b.Category.Slug, b.Category.NameAz, b.Category.NameEn),
                b.Status, b.IsHidden, b.UploadedBy.FullName, b.CreatedUtc))
            .ToPageAsync(query, ct);
    }

    public Task<ManagedBook?> GetManagedAsync(Guid id, CancellationToken ct) =>
        db.Books.AsNoTracking().Where(b => b.Id == id)
            .Select(b => new ManagedBook(
                b.Id, b.Slug, b.Title, b.Description,
                b.Authors.OrderBy(l => l.SortOrder).Select(l => new BookAuthorItem(l.Author.Id, l.Author.FullName, l.Author.IsApproved)).ToList(),
                b.CoverKey, b.CategoryId, new CategoryRef(b.Category.Slug, b.Category.NameAz, b.Category.NameEn),
                b.LanguageCode, b.PublishedYear, b.PageCount, b.PdfSizeBytes, b.Status, b.IsHidden,
                b.UploadedBy.FullName, b.RightsConfirmedUtc, b.CreatedUtc,
                b.History.OrderByDescending(h => h.CreatedUtc)
                    .Select(h => new ModerationEntry(h.Action, h.Actor.FullName, h.Reason, h.CreatedUtc)).ToList(),
                b.RowVersion))
            .AsSplitQuery()
            .SingleOrDefaultAsync(ct);

    public Task<PagedResult<UploadListItem>> SearchUploadsAsync(Guid userId, UploadListQuery query, CancellationToken ct)
    {
        var books = MatchWords(db.Books.AsNoTracking().Where(b => b.UploadedById == userId), query.Search);
        if (query.Status is { } status) books = books.Where(b => b.Status == status);

        return books.OrderByDescending(b => b.CreatedUtc).ThenBy(b => b.Id)
            .Select(b => new UploadListItem(
                b.Id, b.Slug, b.Title,
                b.Authors.OrderBy(l => l.SortOrder).Select(l => new BookAuthorItem(l.Author.Id, l.Author.FullName, l.Author.IsApproved)).ToList(),
                b.CoverKey, new CategoryRef(b.Category.Slug, b.Category.NameAz, b.Category.NameEn),
                b.Status, b.RejectionReason, b.IsHidden, b.HiddenReason, b.CreatedUtc))
            .ToPageAsync(query, ct);
    }

    public Task<UploadDetails?> GetUploadAsync(Guid userId, Guid id, CancellationToken ct) =>
        db.Books.AsNoTracking().Where(b => b.Id == id && b.UploadedById == userId)
            .Select(b => new UploadDetails(
                b.Id, b.Title, b.Description,
                b.Authors.OrderBy(l => l.SortOrder).Select(l => new BookAuthorItem(l.Author.Id, l.Author.FullName, l.Author.IsApproved)).ToList(),
                b.CoverKey, b.CategoryId, b.LanguageCode, b.PublishedYear, b.PageCount, b.PdfSizeBytes,
                b.Status, b.RejectionReason, b.RowVersion))
            .SingleOrDefaultAsync(ct);

    public Task<string?> GetReadablePdfKeyAsync(Guid id, Guid userId, bool isStaff, CancellationToken ct)
    {
        var publicBooks = db.Books.Where(Book.IsPublic);
        return db.Books.Where(b => b.Id == id)
            .Where(b => isStaff || b.UploadedById == userId || publicBooks.Any(p => p.Id == b.Id))
            .Select(b => b.PdfKey)
            .SingleOrDefaultAsync(ct);
    }

    public Task<Book?> FindAsync(Guid id, CancellationToken ct) =>
        db.Books.Include(b => b.Authors).SingleOrDefaultAsync(b => b.Id == id, ct);

    public async Task<IReadOnlyCollection<string>> SlugsStartingWithAsync(string slug, CancellationToken ct) =>
        await db.Books.Where(b => b.Slug.StartsWith(slug)).Select(b => b.Slug).ToHashSetAsync(ct);

    public void Add(Book book) => db.Books.Add(book);

    /// <summary>Every word must appear in the title or in the name of one of the authors.</summary>
    private static IQueryable<Book> MatchWords(IQueryable<Book> books, string? search)
    {
        foreach (var word in SearchText.Words(search))
            books = books.Where(b => b.SearchTitle.Contains(word) || b.Authors.Any(l => l.Author.SearchName.Contains(word)));
        return books;
    }
}
