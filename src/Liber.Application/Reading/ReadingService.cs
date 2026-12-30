using Liber.Application.Books;
using Liber.Application.Common;
using Liber.Domain.Community;

namespace Liber.Application.Reading;

public interface IReadingRepository
{
    Task<PagedResult<ReadingListItem>> SearchAsync(Guid userId, ReadingListQuery query, CancellationToken ct);
    Task<ReadingPlace?> GetPlaceAsync(Guid userId, Guid bookId, CancellationToken ct);
    Task<UserBook?> FindAsync(Guid userId, Guid bookId, CancellationToken ct);

    /// <summary>Safe to call at the same moment from two open windows.</summary>
    Task<UserBook> GetOrAddAsync(Guid userId, Guid bookId, CancellationToken ct);

    Task<ReadingGoal?> FindGoalAsync(Guid userId, int year, CancellationToken ct);
    Task SetGoalAsync(Guid userId, int year, int targetBooks, CancellationToken ct);
    Task RemoveGoalAsync(Guid userId, int year, CancellationToken ct);

    /// <summary>Months without a finished book are left out.</summary>
    Task<IReadOnlyList<FinishedInMonth>> GetFinishedMonthsAsync(Guid userId, int year, CancellationToken ct);
    Task<IReadOnlyList<FinishedInCategory>> GetFinishedCategoriesAsync(Guid userId, int year, CancellationToken ct);
    Task<int?> GetFirstFinishedYearAsync(Guid userId, CancellationToken ct);
    Task<int> CountShelfAsync(Guid userId, ReadingShelf shelf, CancellationToken ct);
}

public interface IReadingService
{
    Task<PagedResult<ReadingListItem>> SearchAsync(Guid userId, ReadingListQuery query, CancellationToken ct);
    Task<Result> SetShelfAsync(Guid userId, Guid bookId, ReadingShelf shelf, CancellationToken ct);
    Task<Result> RemoveFromShelfAsync(Guid userId, Guid bookId, CancellationToken ct);
    Task<Result> SavePageAsync(Guid userId, Guid bookId, int page, CancellationToken ct);
    Task<ReadingStatistics> GetStatisticsAsync(Guid userId, int? year, CancellationToken ct);
    Task<Result> SetGoalAsync(Guid userId, int targetBooks, CancellationToken ct);
    Task<Result> RemoveGoalAsync(Guid userId, CancellationToken ct);
}

public sealed class ReadingService(IReadingRepository reading, IBookRepository books, IUnitOfWork unitOfWork, TimeProvider clock)
    : IReadingService
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public Task<PagedResult<ReadingListItem>> SearchAsync(Guid userId, ReadingListQuery query, CancellationToken ct) =>
        reading.SearchAsync(userId, query, ct);

    public async Task<Result> SetShelfAsync(Guid userId, Guid bookId, ReadingShelf shelf, CancellationToken ct)
    {
        if (!await books.IsPublicAsync(bookId, ct)) return Errors.Books.NotFound;
        (await reading.GetOrAddAsync(userId, bookId, ct)).MoveTo(shelf, Now);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> RemoveFromShelfAsync(Guid userId, Guid bookId, CancellationToken ct)
    {
        (await reading.FindAsync(userId, bookId, ct))?.MoveTo(null, Now);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> SavePageAsync(Guid userId, Guid bookId, int page, CancellationToken ct)
    {
        if (await books.CheckPageAsync(bookId, page, ct) is { } error) return error;
        (await reading.GetOrAddAsync(userId, bookId, ct)).StopAt(page, Now);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<ReadingStatistics> GetStatisticsAsync(Guid userId, int? year, CancellationToken ct)
    {
        var currentYear = clock.Today().Year;
        var shownYear = year ?? currentYear;
        return new ReadingStatistics(
            shownYear,
            await reading.GetFirstFinishedYearAsync(userId, ct) ?? currentYear,
            currentYear,
            (await reading.FindGoalAsync(userId, shownYear, ct))?.TargetBooks,
            FillGaps(await reading.GetFinishedMonthsAsync(userId, shownYear, ct)),
            await reading.GetFinishedCategoriesAsync(userId, shownYear, ct),
            await reading.CountShelfAsync(userId, ReadingShelf.WantToRead, ct),
            await reading.CountShelfAsync(userId, ReadingShelf.Reading, ct));
    }

    public async Task<Result> SetGoalAsync(Guid userId, int targetBooks, CancellationToken ct)
    {
        await reading.SetGoalAsync(userId, clock.Today().Year, targetBooks, ct);
        return Result.Success();
    }

    public async Task<Result> RemoveGoalAsync(Guid userId, CancellationToken ct)
    {
        await reading.RemoveGoalAsync(userId, clock.Today().Year, ct);
        return Result.Success();
    }

    public static IReadOnlyList<FinishedInMonth> FillGaps(IReadOnlyList<FinishedInMonth> months)
    {
        var known = months.ToDictionary(m => m.Month);
        return Enumerable.Range(1, 12).Select(month => known.GetValueOrDefault(month) ?? new FinishedInMonth(month, 0, 0)).ToList();
    }
}

internal static class BookPages
{
    /// <summary>Null when readers can open the book at this page.</summary>
    public static async Task<Error?> CheckPageAsync(this IBookRepository books, Guid bookId, int page, CancellationToken ct) =>
        await books.GetPublicPageCountAsync(bookId, ct) is not { } pageCount ? Errors.Books.NotFound
        : page < 1 || page > pageCount ? Errors.Books.PageInvalid
        : null;
}
