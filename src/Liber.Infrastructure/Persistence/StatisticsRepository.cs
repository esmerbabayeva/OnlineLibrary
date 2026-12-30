using Liber.Application.Categories;
using Liber.Application.Common;
using Liber.Application.Statistics;
using Liber.Domain.Catalog;
using Liber.Domain.Community;
using Microsoft.EntityFrameworkCore;

namespace Liber.Infrastructure.Persistence;

internal sealed class StatisticsRepository(LiberDbContext db) : IStatisticsRepository
{
    private IQueryable<Book> PublicBooks => db.Books.Where(Book.IsPublic);

    private IQueryable<Report> OpenReports => db.Reports.Where(r => r.Status == ReportStatus.Open && !r.Book.IsDeleted);

    public async Task<StaffSummary> GetSummaryAsync(CancellationToken ct) => new(
        await db.Books.CountAsync(b => b.Status == BookStatus.Pending, ct),
        await OpenReports.CountAsync(ct),
        await db.BookRequests.CountAsync(r => r.Status == BookRequestStatus.Open, ct));

    public async Task<LibraryTotals> GetTotalsAsync(CancellationToken ct)
    {
        var summary = await GetSummaryAsync(ct);
        return new LibraryTotals(
            await PublicBooks.CountAsync(ct),
            summary.PendingBooks,
            await db.Books.CountAsync(b => b.IsHidden, ct),
            await db.Authors.CountAsync(a => a.IsApproved, ct),
            await db.Users.CountAsync(ct),
            await db.Users.CountAsync(u => u.IsBlocked, ct),
            await db.Books.SumAsync(b => b.Stats.DownloadCount, ct),
            await PublicBooks.Join(db.Favorites, b => b.Id, f => f.BookId, (_, f) => f).CountAsync(ct),
            await db.Reviews.CountAsync(r => !r.IsHidden && !r.Book.IsDeleted, ct),
            summary.OpenReports,
            await db.Books.SumAsync(b => b.PdfSizeBytes, ct));
    }

    public async Task<IReadOnlyList<MonthlyActivity>> GetMonthsAsync(DateOnly from, CancellationToken ct)
    {
        var fromUtc = from.StartUtc();
        var users = await CountByMonthAsync(db.Users.Select(u => u.CreatedUtc), fromUtc, ct);
        var books = await CountByMonthAsync(PublicBooks.Select(b => b.ApprovedUtc!.Value), fromUtc, ct);
        var downloads = await CountByMonthAsync(db.BookDownloads.Select(d => d.FirstDownloadedUtc), fromUtc, ct);

        return users.Keys.Union(books.Keys).Union(downloads.Keys)
            .Select(month => new MonthlyActivity(
                month, users.GetValueOrDefault(month), books.GetValueOrDefault(month), downloads.GetValueOrDefault(month)))
            .ToList();
    }

    public async Task<IReadOnlyList<CategoryShare>> GetCategoriesAsync(CancellationToken ct) =>
        await db.Categories.OrderBy(c => c.SortOrder).ThenBy(c => c.NameAz)
            .Select(c => new CategoryShare(
                new CategoryRef(c.Slug, c.NameAz, c.NameEn),
                db.Books.Where(Book.IsPublic).Count(b => b.CategoryId == c.Id),
                db.Books.Where(Book.IsPublic).Where(b => b.CategoryId == c.Id).Sum(b => b.Stats.DownloadCount)))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<PopularBook>> GetPopularBooksAsync(int count, CancellationToken ct) =>
        await PublicBooks.Where(b => b.Stats.DownloadCount > 0)
            .OrderByDescending(b => b.Stats.DownloadCount).ThenByDescending(b => b.Stats.RatingScore).ThenBy(b => b.Id)
            .Take(count)
            .Select(b => new PopularBook(b.Slug, b.Title, b.Stats.DownloadCount))
            .ToListAsync(ct);

    private static async Task<Dictionary<string, int>> CountByMonthAsync(
        IQueryable<DateTime> moments, DateTime fromUtc, CancellationToken ct)
    {
        var hours = LibraryTime.Offset.TotalHours;
        var months = await moments.Where(moment => moment >= fromUtc)
            .Select(moment => moment.AddHours(hours))
            .GroupBy(local => new { local.Year, local.Month })
            .Select(group => new { group.Key.Year, group.Key.Month, Count = group.Count() })
            .ToListAsync(ct);
        return months.ToDictionary(m => StatisticsService.MonthKey(m.Year, m.Month), m => m.Count);
    }
}
