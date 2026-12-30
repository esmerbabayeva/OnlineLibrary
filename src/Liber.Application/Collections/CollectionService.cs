using Liber.Application.Books;
using Liber.Application.Common;
using Liber.Domain.Common;
using Liber.Domain.Community;

namespace Liber.Application.Collections;

public interface ICollectionRepository
{
    /// <summary>Shared collections with at least one book, the last changed first.</summary>
    Task<PagedResult<CollectionListItem>> SearchPublicAsync(CollectionListQuery query, CancellationToken ct);
    Task<PagedResult<CollectionListItem>> SearchOwnAsync(Guid ownerId, CollectionListQuery query, CancellationToken ct);
    Task<CollectionDetails?> GetAsync(string slug, Guid? readerId, CancellationToken ct);
    Task<IReadOnlyList<CollectionChoice>> ListChoicesAsync(Guid ownerId, Guid bookId, CancellationToken ct);
    Task<int> CountAsync(Guid ownerId, CancellationToken ct);
    Task<Collection?> FindOwnAsync(Guid ownerId, Guid id, CancellationToken ct);
    Task<IReadOnlyCollection<string>> SlugsStartingWithAsync(string slug, CancellationToken ct);
    void Add(Collection collection);
    Task<bool> RemoveAsync(Guid ownerId, Guid id, CancellationToken ct);
}

public interface ICollectionService
{
    Task<PagedResult<CollectionListItem>> SearchPublicAsync(CollectionListQuery query, CancellationToken ct);
    Task<PagedResult<CollectionListItem>> SearchOwnAsync(Guid ownerId, CollectionListQuery query, CancellationToken ct);
    Task<Result<CollectionDetails>> GetAsync(string slug, Guid? readerId, CancellationToken ct);
    Task<IReadOnlyList<CollectionChoice>> ListChoicesAsync(Guid ownerId, Guid bookId, CancellationToken ct);
    Task<Result<CollectionChoice>> CreateAsync(Guid ownerId, CreateCollectionRequest request, CancellationToken ct);
    Task<Result> UpdateAsync(Guid ownerId, Guid id, UpdateCollectionRequest request, CancellationToken ct);
    Task<Result> DeleteAsync(Guid ownerId, Guid id, CancellationToken ct);
    Task<Result> AddBookAsync(Guid ownerId, Guid id, Guid bookId, CancellationToken ct);
    Task<Result> RemoveBookAsync(Guid ownerId, Guid id, Guid bookId, CancellationToken ct);
    Task<Result> ArrangeAsync(Guid ownerId, Guid id, ArrangeCollectionRequest request, CancellationToken ct);
}

public sealed class CollectionService(ICollectionRepository repository, IBookRepository books, IUnitOfWork unitOfWork, TimeProvider clock)
    : ICollectionService
{
    public Task<PagedResult<CollectionListItem>> SearchPublicAsync(CollectionListQuery query, CancellationToken ct) =>
        repository.SearchPublicAsync(query, ct);

    public Task<PagedResult<CollectionListItem>> SearchOwnAsync(Guid ownerId, CollectionListQuery query, CancellationToken ct) =>
        repository.SearchOwnAsync(ownerId, query, ct);

    public async Task<Result<CollectionDetails>> GetAsync(string slug, Guid? readerId, CancellationToken ct) =>
        await repository.GetAsync(slug, readerId, ct) is { } collection ? collection : Errors.Collections.NotFound;

    public Task<IReadOnlyList<CollectionChoice>> ListChoicesAsync(Guid ownerId, Guid bookId, CancellationToken ct) =>
        repository.ListChoicesAsync(ownerId, bookId, ct);

    public async Task<Result<CollectionChoice>> CreateAsync(Guid ownerId, CreateCollectionRequest request, CancellationToken ct)
    {
        if (request.BookId is { } wanted && !await books.IsPublicAsync(wanted, ct)) return Errors.Books.NotFound;
        if (await repository.CountAsync(ownerId, ct) >= Collection.MaxPerReader) return Errors.Collections.TooMany;

        var title = request.Title.Trim();
        var slug = Slug.Create(title, "kolleksiya");
        var collection = new Collection(
            ownerId, Slug.MakeUnique(slug, await repository.SlugsStartingWithAsync(slug, ct)), title, request.Description.NullIfBlank(), request.IsPublic);
        if (request.BookId is { } bookId) collection.Add(bookId);
        repository.Add(collection);
        await unitOfWork.SaveChangesAsync(ct);
        return new CollectionChoice(collection.Id, collection.Slug, collection.Title, collection.IsPublic, request.BookId is not null);
    }

    public Task<Result> UpdateAsync(Guid ownerId, Guid id, UpdateCollectionRequest request, CancellationToken ct) =>
        ChangeAsync(ownerId, id, collection => collection.Update(request.Title.Trim(), request.Description.NullIfBlank(), request.IsPublic), ct);

    public async Task<Result> DeleteAsync(Guid ownerId, Guid id, CancellationToken ct) =>
        await repository.RemoveAsync(ownerId, id, ct) ? Result.Success() : Errors.Collections.NotFound;

    public async Task<Result> AddBookAsync(Guid ownerId, Guid id, Guid bookId, CancellationToken ct)
    {
        var collection = await repository.FindOwnAsync(ownerId, id, ct);
        if (collection is null) return Errors.Collections.NotFound;
        if (collection.Contains(bookId)) return Result.Success();
        if (!await books.IsPublicAsync(bookId, ct)) return Errors.Books.NotFound;
        if (collection.Books.Count >= Collection.MaxBooks) return Errors.Collections.Full;

        collection.Add(bookId);
        return await SaveAsync(collection, ct);
    }

    public Task<Result> RemoveBookAsync(Guid ownerId, Guid id, Guid bookId, CancellationToken ct) =>
        ChangeAsync(ownerId, id, collection => collection.Remove(bookId), ct);

    public Task<Result> ArrangeAsync(Guid ownerId, Guid id, ArrangeCollectionRequest request, CancellationToken ct) =>
        ChangeAsync(ownerId, id, collection => collection.Arrange(request.BookIds), ct);

    private async Task<Result> ChangeAsync(Guid ownerId, Guid id, Action<Collection> change, CancellationToken ct)
    {
        var collection = await repository.FindOwnAsync(ownerId, id, ct);
        if (collection is null) return Errors.Collections.NotFound;
        change(collection);
        return await SaveAsync(collection, ct);
    }

    /// <summary>A change of the books alone also moves the collection to the top of the list and is seen by the version check.</summary>
    private async Task<Result> SaveAsync(Collection collection, CancellationToken ct)
    {
        collection.UpdatedUtc = clock.GetUtcNow().UtcDateTime;
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
