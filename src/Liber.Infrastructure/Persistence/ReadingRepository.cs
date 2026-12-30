using Liber.Application.Categories;
using Liber.Application.Common;
using Liber.Application.Reading;
using Liber.Domain.Catalog;
using Liber.Domain.Community;
using Microsoft.EntityFrameworkCore;

namespace Liber.Infrastructure.Persistence;

internal sealed class ReadingRepository(LiberDbContext db) : IReadingRepository
{
    public async Task<PagedResult<ReadingListItem>> SearchAsync(Guid userId, ReadingListQuery query, CancellationToken ct)
    {
        var places = db.UserBooks.AsNoTracking().Where(u => u.UserId == userId && u.Shelf != null);
        if (query.Shelf is { } shelf) places = places.Where(u => u.Shelf == shelf);

        var page = await places
            .Join(db.Books.Where(Book.IsPublic).MatchWords(query.Search), u => u.BookId, b => b.Id, (place, book) => new { place, book.PageCount })
            .OrderByDescending(x => x.place.Shelf == ReadingShelf.Reading ? x.place.LastReadUtc ?? x.place.ShelvedUtc : x.place.ShelvedUtc)
            .ThenBy(x => x.place.BookId)
            .ToPageAsync(query, ct);

        var ids = page.Items.Select(x => x.place.BookId).ToList();
        var books = await db.Books.AsNoTracking().Where(b => ids.Contains(b.Id)).ToListItems().ToDictionaryAsync(b => b.Id, ct);
        var items = page.Items
            .Where(x => books.ContainsKey(x.place.BookId))
            .Select(x => new ReadingListItem(
                books[x.place.BookId], x.PageCount, x.place.LastPage, x.place.LastReadUtc, x.place.ShelvedUtc!.Value))
            .ToList();
        return new PagedResult<ReadingListItem>(items, page.Page, page.PageSize, page.TotalCount);
    }

    public Task<ReadingPlace?> GetPlaceAsync(Guid userId, Guid bookId, CancellationToken ct) =>
        Mine(userId, bookId).Select(u => new ReadingPlace(u.Shelf, u.LastPage)).SingleOrDefaultAsync(ct);

    public Task<UserBook?> FindAsync(Guid userId, Guid bookId, CancellationToken ct) => Mine(userId, bookId).SingleOrDefaultAsync(ct);

    public async Task<UserBook> GetOrAddAsync(Guid userId, Guid bookId, CancellationToken ct)
    {
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO UserBooks (UserId, BookId)
            SELECT {userId}, {bookId}
            WHERE NOT EXISTS (SELECT 1 FROM UserBooks WITH (UPDLOCK, HOLDLOCK) WHERE UserId = {userId} AND BookId = {bookId})
            """, ct);
        return await Mine(userId, bookId).SingleAsync(ct);
    }

    public Task<ReadingGoal?> FindGoalAsync(Guid userId, int year, CancellationToken ct) =>
        db.ReadingGoals.AsNoTracking().SingleOrDefaultAsync(g => g.UserId == userId && g.Year == year, ct);

    public Task SetGoalAsync(Guid userId, int year, int targetBooks, CancellationToken ct) => db.Database.ExecuteSqlAsync($"""
        MERGE ReadingGoals WITH (HOLDLOCK) AS goal
        USING (SELECT {userId} AS UserId, {year} AS [Year]) AS wanted ON goal.UserId = wanted.UserId AND goal.[Year] = wanted.[Year]
        WHEN MATCHED THEN UPDATE SET TargetBooks = {targetBooks}
        WHEN NOT MATCHED THEN INSERT (UserId, [Year], TargetBooks) VALUES (wanted.UserId, wanted.[Year], {targetBooks});
        """, ct);

    public Task RemoveGoalAsync(Guid userId, int year, CancellationToken ct) =>
        db.ReadingGoals.Where(g => g.UserId == userId && g.Year == year).ExecuteDeleteAsync(ct);

    public async Task<IReadOnlyList<FinishedInMonth>> GetFinishedMonthsAsync(Guid userId, int year, CancellationToken ct)
    {
        var hours = LibraryTime.Offset.TotalHours;
        return await FinishedIn(userId, year)
            .Join(AllBooks, u => u.BookId, b => b.Id, (u, b) => new { u.ShelvedUtc!.Value.AddHours(hours).Month, b.PageCount })
            .GroupBy(x => x.Month)
            .Select(group => new FinishedInMonth(group.Key, group.Count(), group.Sum(x => x.PageCount)))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<FinishedInCategory>> GetFinishedCategoriesAsync(Guid userId, int year, CancellationToken ct)
    {
        var rows = await FinishedIn(userId, year)
            .Join(AllBooks, u => u.BookId, b => b.Id, (_, b) => b.Category)
            .GroupBy(c => new { c.Slug, c.NameAz, c.NameEn })
            .Select(group => new { group.Key, Books = group.Count() })
            .OrderByDescending(x => x.Books).ThenBy(x => x.Key.NameAz)
            .ToListAsync(ct);
        return rows.Select(x => new FinishedInCategory(new CategoryRef(x.Key.Slug, x.Key.NameAz, x.Key.NameEn), x.Books)).ToList();
    }

    public async Task<int?> GetFirstFinishedYearAsync(Guid userId, CancellationToken ct)
    {
        var first = await db.UserBooks.Where(u => u.UserId == userId && u.Shelf == ReadingShelf.Finished).MinAsync(u => u.ShelvedUtc, ct);
        return first?.Add(LibraryTime.Offset).Year;
    }

    public Task<int> CountShelfAsync(Guid userId, ReadingShelf shelf, CancellationToken ct) =>
        db.Books.Where(Book.IsPublic)
            .Join(db.UserBooks.Where(u => u.UserId == userId && u.Shelf == shelf), b => b.Id, u => u.BookId, (_, u) => u)
            .CountAsync(ct);

    /// <summary>A book the library later removes or hides was still read.</summary>
    private IQueryable<Book> AllBooks => db.Books.IgnoreQueryFilters();

    private IQueryable<UserBook> Mine(Guid userId, Guid bookId) => db.UserBooks.Where(u => u.UserId == userId && u.BookId == bookId);

    private IQueryable<UserBook> FinishedIn(Guid userId, int year)
    {
        var (from, to) = (new DateOnly(year, 1, 1).StartUtc(), new DateOnly(year + 1, 1, 1).StartUtc());
        return db.UserBooks.Where(u => u.UserId == userId && u.Shelf == ReadingShelf.Finished && u.ShelvedUtc >= from && u.ShelvedUtc < to);
    }
}
