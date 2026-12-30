using FluentValidation;
using Liber.Application.Books;
using Liber.Application.Common;
using Liber.Application.Reading;
using Liber.Application.Reviews;

namespace Liber.Application.Favorites;

public sealed record FavoriteListQuery(string? Search = null, int Page = 1, int PageSize = 24) : IPagedQuery;

/// <summary>What the signed-in reader has done with one book.</summary>
public sealed record ReaderBook(bool IsFavorite, OwnReview? Review, ReadingPlace? Reading);

public sealed class FavoriteListQueryValidator : AbstractValidator<FavoriteListQuery>
{
    public FavoriteListQueryValidator() => this.AddPaging();
}

public interface IFavoriteRepository
{
    Task<PagedResult<BookListItem>> SearchAsync(Guid userId, FavoriteListQuery query, CancellationToken ct);
    Task<bool> ExistsAsync(Guid userId, Guid bookId, CancellationToken ct);

    /// <summary>Does nothing when the book is already there.</summary>
    Task AddAsync(Guid userId, Guid bookId, DateTime utcNow, CancellationToken ct);
    Task RemoveAsync(Guid userId, Guid bookId, CancellationToken ct);
}

public interface IFavoriteService
{
    Task<PagedResult<BookListItem>> SearchAsync(Guid userId, FavoriteListQuery query, CancellationToken ct);
    Task<ReaderBook> GetReaderBookAsync(Guid userId, Guid bookId, CancellationToken ct);
    Task<Result> AddAsync(Guid userId, Guid bookId, CancellationToken ct);
    Task<Result> RemoveAsync(Guid userId, Guid bookId, CancellationToken ct);
}

public sealed class FavoriteService(
    IFavoriteRepository favorites, IReviewRepository reviews, IReadingRepository reading, IBookRepository books, TimeProvider clock)
    : IFavoriteService
{
    public Task<PagedResult<BookListItem>> SearchAsync(Guid userId, FavoriteListQuery query, CancellationToken ct) =>
        favorites.SearchAsync(userId, query, ct);

    public async Task<ReaderBook> GetReaderBookAsync(Guid userId, Guid bookId, CancellationToken ct)
    {
        var review = await reviews.FindOwnAsync(bookId, userId, ct);
        return new ReaderBook(
            await favorites.ExistsAsync(userId, bookId, ct),
            review is null ? null : new OwnReview(review.Id, review.Rating, review.Text, review.IsHidden),
            await reading.GetPlaceAsync(userId, bookId, ct));
    }

    public async Task<Result> AddAsync(Guid userId, Guid bookId, CancellationToken ct)
    {
        if (!await books.IsPublicAsync(bookId, ct)) return Errors.Books.NotFound;
        await favorites.AddAsync(userId, bookId, clock.GetUtcNow().UtcDateTime, ct);
        return Result.Success();
    }

    public async Task<Result> RemoveAsync(Guid userId, Guid bookId, CancellationToken ct)
    {
        await favorites.RemoveAsync(userId, bookId, ct);
        return Result.Success();
    }
}
