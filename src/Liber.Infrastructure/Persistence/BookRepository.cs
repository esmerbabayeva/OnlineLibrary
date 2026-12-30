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
        var books = PublicBooks.MatchWords(query.Search);
        if (query.Category is not null) books = books.Where(b => b.Category.Slug == query.Category);
        if (query.Author is not null) books = books.Where(b => b.Authors.Any(l => l.Author.Slug == query.Author));
        if (query.Language is not null) books = books.Where(b => b.LanguageCode == query.Language);
        if (query.YearFrom is { } from) books = books.Where(b => b.PublishedYear >= from);
        if (query.YearTo is { } to) books = books.Where(b => b.PublishedYear <= to);

        var sorted = query.Sort switch
        {
            BookSort.Rating => books.OrderByDescending(b => b.Stats.RatingScore).ThenByDescending(b => b.Stats.RatingCount),
            BookSort.Downloads => books.OrderByDescending(b => b.Stats.DownloadCount).ThenByDescending(b => b.Stats.RatingScore),
            BookSort.Title => books.OrderBy(b => b.SearchTitle),
            _ => books.OrderByDescending(b => b.ApprovedUtc)
        };

        return sorted.ThenBy(b => b.Id).ToListItems().ToPageAsync(query, ct);
    }

    public Task<BookDetails?> GetPublicAsync(string slug, CancellationToken ct) =>
        PublicBooks.Where(b => b.Slug == slug)
            .Select(b => new BookDetails(
                b.Id, b.Slug, b.Title, b.Description,
                b.Authors.OrderBy(l => l.SortOrder).Select(l => new AuthorRef(l.Author.Id, l.Author.Slug, l.Author.FullName)).ToList(),
                b.CoverKey, new CategoryRef(b.Category.Slug, b.Category.NameAz, b.Category.NameEn),
                b.LanguageCode, b.PublishedYear, b.PageCount, b.PdfSizeBytes,
                b.Stats.RatingAverage, b.Stats.RatingCount, b.Stats.DownloadCount, b.UploadedBy.FullName, b.ApprovedUtc!.Value))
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
        var books = db.Books.AsNoTracking().MatchWords(query.Search);
        if (query.Category is not null) books = books.Where(b => b.Category.Slug == query.Category);
        if (query.Status is { } status) books = books.Where(b => b.Status == status);

        if (query.IsHidden is { } isHidden) books = books.Where(b => b.IsHidden == isHidden);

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
                b.LanguageCode, b.PublishedYear, b.PageCount, b.PdfSizeBytes, b.Status, b.IsHidden, b.HiddenReason,
                b.UploadedBy.FullName, b.RightsConfirmedUtc, b.CreatedUtc,
                b.History.OrderByDescending(h => h.CreatedUtc)
                    .Select(h => new ModerationEntry(h.Action, h.Actor.FullName, h.Reason, h.CreatedUtc)).ToList(),
                b.RowVersion))
            .AsSplitQuery()
            .SingleOrDefaultAsync(ct);

    public Task<PagedResult<UploadListItem>> SearchUploadsAsync(Guid userId, UploadListQuery query, CancellationToken ct)
    {
        var books = db.Books.AsNoTracking().Where(b => b.UploadedById == userId).MatchWords(query.Search);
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

    public Task<bool> IsPublicAsync(Guid id, CancellationToken ct) => PublicBooks.AnyAsync(b => b.Id == id, ct);

    public Task<string?> GetPublicSlugAsync(Guid id, CancellationToken ct) =>
        PublicBooks.Where(b => b.Id == id).Select(b => b.Slug).SingleOrDefaultAsync(ct);

    public Task<bool> IsPdfTakenAsync(string sha256, Guid? exceptId, CancellationToken ct) =>
        db.Books.AnyAsync(b => b.PdfSha256 == sha256 && b.Status != BookStatus.Rejected && b.Id != exceptId, ct);

    public Task<int> CountUnpublishedAsync(Guid uploaderId, CancellationToken ct) =>
        db.Books.CountAsync(b => b.UploadedById == uploaderId && b.Status != BookStatus.Approved, ct);

    public Task<int?> GetPublicPageCountAsync(Guid id, CancellationToken ct) =>
        PublicBooks.Where(b => b.Id == id).Select(b => (int?)b.PageCount).SingleOrDefaultAsync(ct);

    public Task<StoredPdf?> GetReadablePdfAsync(Guid id, Guid userId, bool isStaff, CancellationToken ct)
    {
        var publicBooks = db.Books.Where(Book.IsPublic);
        return db.Books.Where(b => b.Id == id)
            .Select(b => new { b.PdfKey, b.Title, b.UploadedById, IsPublic = publicBooks.Any(p => p.Id == b.Id) })
            .Where(b => isStaff || b.UploadedById == userId || b.IsPublic)
            .Select(b => new StoredPdf(b.PdfKey, b.Title, b.IsPublic))
            .SingleOrDefaultAsync(ct);
    }

    public async Task CountDownloadAsync(Guid id, Guid userId, DateTime utcNow, CancellationToken ct)
    {
        // The range lock makes two simultaneous first downloads of one reader count once.
        var isFirst = await db.Database.ExecuteSqlAsync($"""
            INSERT INTO BookDownloads (UserId, BookId, FirstDownloadedUtc, LastDownloadedUtc)
            SELECT {userId}, {id}, {utcNow}, {utcNow}
            WHERE NOT EXISTS (SELECT 1 FROM BookDownloads WITH (UPDLOCK, HOLDLOCK) WHERE UserId = {userId} AND BookId = {id})
            """, ct) == 1;

        if (isFirst)
            await db.BookStats.Where(s => s.BookId == id)
                .ExecuteUpdateAsync(set => set.SetProperty(s => s.DownloadCount, s => s.DownloadCount + 1), ct);
        else
            await db.BookDownloads.Where(d => d.UserId == userId && d.BookId == id)
                .ExecuteUpdateAsync(set => set.SetProperty(d => d.LastDownloadedUtc, utcNow), ct);
    }

    public Task<Book?> FindAsync(Guid id, CancellationToken ct) =>
        db.Books.Include(b => b.Authors).SingleOrDefaultAsync(b => b.Id == id, ct);

    public async Task<IReadOnlyCollection<string>> SlugsStartingWithAsync(string slug, CancellationToken ct) =>
        await db.Books.Where(b => b.Slug.StartsWith(slug)).Select(b => b.Slug).ToHashSetAsync(ct);

    public void Add(Book book) => db.Books.Add(book);
}
