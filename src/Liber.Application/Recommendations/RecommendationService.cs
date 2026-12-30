using FluentValidation;
using Liber.Application.Books;
using Liber.Application.Common;
using Liber.Domain.Community;

namespace Liber.Application.Recommendations;

/// <summary>KnowsReader is false until the reader chooses an interest or likes a book, so there is nothing to go by yet.</summary>
public sealed record RecommendedBooks(bool KnowsReader, IReadOnlyList<BookListItem> Books);

public sealed record SetInterestsRequest(IReadOnlyList<Guid> CategoryIds);

public sealed class SetInterestsRequestValidator : AbstractValidator<SetInterestsRequest>
{
    public const int MaxCategories = 100;

    public SetInterestsRequestValidator() =>
        RuleFor(x => x.CategoryIds).Cascade(CascadeMode.Stop)
            .NotNull().WithErrorCode("validation.required")
            .Must(ids => ids.Count <= MaxCategories).WithErrorCode("validation.out_of_range");
}

public interface IRecommendationRepository
{
    /// <summary>Books that share an author or a category with this one. The language alone does not make two books similar.</summary>
    Task<IReadOnlyList<BookListItem>> GetSimilarAsync(Guid bookId, int count, CancellationToken ct);
    Task<bool> KnowsReaderAsync(Guid userId, CancellationToken ct);

    /// <summary>Books the reader has not met yet, from their interests and from the categories and authors they like.</summary>
    Task<IReadOnlyList<BookListItem>> GetForReaderAsync(Guid userId, int count, CancellationToken ct);
    Task<IReadOnlyList<Guid>> GetInterestsAsync(Guid userId, CancellationToken ct);
    Task<bool> CategoriesExistAsync(IReadOnlyCollection<Guid> categoryIds, CancellationToken ct);
    Task<List<UserInterest>> FindInterestsAsync(Guid userId, CancellationToken ct);
    void Add(UserInterest interest);
    void Remove(UserInterest interest);
}

public interface IRecommendationService
{
    Task<Result<IReadOnlyList<BookListItem>>> GetSimilarAsync(Guid bookId, CancellationToken ct);
    Task<RecommendedBooks> GetForReaderAsync(Guid userId, CancellationToken ct);
    Task<IReadOnlyList<Guid>> GetInterestsAsync(Guid userId, CancellationToken ct);
    Task<Result> SetInterestsAsync(Guid userId, SetInterestsRequest request, CancellationToken ct);
}

public sealed class RecommendationService(IRecommendationRepository repository, IBookRepository books, IUnitOfWork unitOfWork)
    : IRecommendationService
{
    /// <summary>One shelf on a wide screen.</summary>
    public const int ShelfSize = 6;

    public async Task<Result<IReadOnlyList<BookListItem>>> GetSimilarAsync(Guid bookId, CancellationToken ct)
    {
        if (!await books.IsPublicAsync(bookId, ct)) return Errors.Books.NotFound;
        return Result<IReadOnlyList<BookListItem>>.Of(await repository.GetSimilarAsync(bookId, ShelfSize, ct));
    }

    public async Task<RecommendedBooks> GetForReaderAsync(Guid userId, CancellationToken ct) =>
        await repository.KnowsReaderAsync(userId, ct)
            ? new RecommendedBooks(true, await repository.GetForReaderAsync(userId, ShelfSize, ct))
            : new RecommendedBooks(false, []);

    public Task<IReadOnlyList<Guid>> GetInterestsAsync(Guid userId, CancellationToken ct) => repository.GetInterestsAsync(userId, ct);

    public async Task<Result> SetInterestsAsync(Guid userId, SetInterestsRequest request, CancellationToken ct)
    {
        var wanted = request.CategoryIds.ToHashSet();
        if (!await repository.CategoriesExistAsync(wanted, ct)) return Errors.Books.CategoryInvalid;

        var current = await repository.FindInterestsAsync(userId, ct);
        foreach (var interest in current.Where(i => !wanted.Contains(i.CategoryId))) repository.Remove(interest);
        foreach (var categoryId in wanted.Except(current.Select(i => i.CategoryId)))
            repository.Add(new UserInterest { UserId = userId, CategoryId = categoryId });
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
