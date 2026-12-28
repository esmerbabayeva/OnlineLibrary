using Liber.Application.Categories;

namespace Liber.Application.Statistics;

public sealed record StaffSummary(int PendingBooks, int OpenReports);

public sealed record LibraryTotals(
    int Books, int PendingBooks, int HiddenBooks, int Authors, int Users, int BlockedUsers, int Downloads, int Favorites, int Reviews,
    int OpenReports, long StorageBytes);

/// <summary>Month is written as "2026-12".</summary>
public sealed record MonthlyActivity(string Month, int NewUsers, int NewBooks, int Downloads);

public sealed record CategoryShare(CategoryRef Category, int Books, int Downloads);

public sealed record PopularBook(string Slug, string Title, int Downloads);

public sealed record LibraryStatistics(
    LibraryTotals Totals, IReadOnlyList<MonthlyActivity> Months, IReadOnlyList<CategoryShare> Categories, IReadOnlyList<PopularBook> PopularBooks);

public interface IStatisticsRepository
{
    Task<StaffSummary> GetSummaryAsync(CancellationToken ct);
    Task<LibraryTotals> GetTotalsAsync(CancellationToken ct);

    /// <summary>Counts since the first day of the given local month. Months without activity are left out.</summary>
    Task<IReadOnlyList<MonthlyActivity>> GetMonthsAsync(DateOnly from, TimeSpan utcOffset, CancellationToken ct);
    Task<IReadOnlyList<CategoryShare>> GetCategoriesAsync(CancellationToken ct);
    Task<IReadOnlyList<PopularBook>> GetPopularBooksAsync(int count, CancellationToken ct);
}

public interface IStatisticsService
{
    Task<StaffSummary> GetSummaryAsync(CancellationToken ct);
    Task<LibraryStatistics> GetAsync(CancellationToken ct);
}

public sealed class StatisticsService(IStatisticsRepository repository, TimeProvider clock) : IStatisticsService
{
    public const int MonthCount = 12;

    private const int PopularCount = 5;

    /// <summary>Baku has no daylight saving time.</summary>
    private static readonly TimeSpan BakuOffset = TimeSpan.FromHours(4);

    public Task<StaffSummary> GetSummaryAsync(CancellationToken ct) => repository.GetSummaryAsync(ct);

    public async Task<LibraryStatistics> GetAsync(CancellationToken ct)
    {
        var today = clock.GetUtcNow().ToOffset(BakuOffset);
        var first = new DateOnly(today.Year, today.Month, 1).AddMonths(1 - MonthCount);
        return new LibraryStatistics(
            await repository.GetTotalsAsync(ct),
            FillGaps(first, await repository.GetMonthsAsync(first, BakuOffset, ct)),
            await repository.GetCategoriesAsync(ct),
            await repository.GetPopularBooksAsync(PopularCount, ct));
    }

    public static string MonthKey(int year, int month) => $"{year:D4}-{month:D2}";

    public static IReadOnlyList<MonthlyActivity> FillGaps(DateOnly first, IReadOnlyList<MonthlyActivity> months)
    {
        var known = months.ToDictionary(m => m.Month);
        return Enumerable.Range(0, MonthCount)
            .Select(first.AddMonths)
            .Select(date => MonthKey(date.Year, date.Month))
            .Select(key => known.GetValueOrDefault(key) ?? new MonthlyActivity(key, 0, 0, 0))
            .ToList();
    }
}
