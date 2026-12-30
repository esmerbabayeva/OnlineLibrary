using Liber.Application.Books;
using Liber.Application.Common;
using Liber.Domain.Community;
using Microsoft.Extensions.Logging;

namespace Liber.Application.Reviews;

public interface IReviewRepository
{
    Task<PagedResult<ReviewItem>> SearchPublicAsync(Guid bookId, ReviewListQuery query, CancellationToken ct);
    Task<PagedResult<ManagedReviewListItem>> SearchAllAsync(ManagedReviewListQuery query, CancellationToken ct);
    Task<Review?> FindAsync(Guid id, CancellationToken ct);
    Task<Review?> FindOwnAsync(Guid bookId, Guid userId, CancellationToken ct);
    void Add(Review review);
    Task ChangeRatingAsync(Guid bookId, RatingChange change, CancellationToken ct);
}

public interface IReviewService
{
    Task<Result<PagedResult<ReviewItem>>> SearchPublicAsync(Guid bookId, ReviewListQuery query, CancellationToken ct);
    Task<Result> SaveAsync(Guid userId, Guid bookId, SaveReviewRequest request, CancellationToken ct);
    Task<Result> DeleteAsync(Guid userId, Guid bookId, CancellationToken ct);
    Task<PagedResult<ManagedReviewListItem>> SearchAllAsync(ManagedReviewListQuery query, CancellationToken ct);
    Task<Result> SetHiddenAsync(Guid actorId, Guid id, bool isHidden, CancellationToken ct);
}

public sealed class ReviewService(
    IReviewRepository reviews, IBookRepository books, IUnitOfWork unitOfWork, ILogger<ReviewService> logger) : IReviewService
{
    public async Task<Result<PagedResult<ReviewItem>>> SearchPublicAsync(Guid bookId, ReviewListQuery query, CancellationToken ct) =>
        await books.IsPublicAsync(bookId, ct) ? await reviews.SearchPublicAsync(bookId, query, ct) : Errors.Books.NotFound;

    public Task<PagedResult<ManagedReviewListItem>> SearchAllAsync(ManagedReviewListQuery query, CancellationToken ct) =>
        reviews.SearchAllAsync(query, ct);

    public async Task<Result> SaveAsync(Guid userId, Guid bookId, SaveReviewRequest request, CancellationToken ct)
    {
        if (!await books.IsPublicAsync(bookId, ct)) return Errors.Books.NotFound;
        var review = await reviews.FindOwnAsync(bookId, userId, ct);
        if (review is { IsHidden: true }) return Errors.Reviews.Hidden;

        var before = review?.CountedRating;
        var text = request.Text.NullIfBlank();
        if (review is null) reviews.Add(review = new Review(bookId, userId, request.Rating, text));
        else review.Update(request.Rating, text);
        return await SaveAsync(review, before, ct);
    }

    public async Task<Result> DeleteAsync(Guid userId, Guid bookId, CancellationToken ct)
    {
        var review = await reviews.FindOwnAsync(bookId, userId, ct);
        if (review is null) return Errors.Reviews.NotFound;
        // Otherwise deleting a hidden review and writing it again would undo the decision of the staff.
        if (review.IsHidden) return Errors.Reviews.Hidden;

        var before = review.CountedRating;
        review.Delete();
        return await SaveAsync(review, before, ct);
    }

    public async Task<Result> SetHiddenAsync(Guid actorId, Guid id, bool isHidden, CancellationToken ct)
    {
        var review = await reviews.FindAsync(id, ct);
        if (review is null) return Errors.Reviews.NotFound;

        var before = review.CountedRating;
        review.IsHidden = isHidden;
        logger.LogInformation("User {ActorId} set hidden={IsHidden} for review {ReviewId}", actorId, isHidden, id);
        return await SaveAsync(review, before, ct);
    }

    private Task<Result> SaveAsync(Review review, int? ratingBefore, CancellationToken ct) => unitOfWork.InTransactionAsync(async () =>
    {
        await unitOfWork.SaveChangesAsync(ct);
        await reviews.ChangeRatingAsync(review.BookId, RatingChange.Between(ratingBefore, review.CountedRating), ct);
        return Result.Success();
    }, ct);
}
