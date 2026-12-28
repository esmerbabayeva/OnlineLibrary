using Liber.Application.Authors;
using Liber.Application.Categories;
using Liber.Application.Common;
using Liber.Application.Images;
using Liber.Domain.Catalog;
using Microsoft.Extensions.Logging;

namespace Liber.Application.Books;

public interface IBookRepository
{
    Task<PagedResult<BookListItem>> SearchPublicAsync(BookListQuery query, CancellationToken ct);
    Task<BookDetails?> GetPublicAsync(string slug, CancellationToken ct);
    Task<BookFilters> GetFiltersAsync(CancellationToken ct);
    Task<PagedResult<ManagedBookListItem>> SearchAllAsync(ManagedBookListQuery query, CancellationToken ct);
    Task<ManagedBook?> GetManagedAsync(Guid id, CancellationToken ct);
    Task<Book?> FindAsync(Guid id, CancellationToken ct);
}

public interface IBookCatalogService
{
    Task<PagedResult<BookListItem>> SearchAsync(BookListQuery query, CancellationToken ct);
    Task<Result<BookDetails>> GetAsync(string slug, CancellationToken ct);
    Task<BookFilters> GetFiltersAsync(CancellationToken ct);
}

public interface IBookManagementService
{
    Task<PagedResult<ManagedBookListItem>> SearchAsync(ManagedBookListQuery query, CancellationToken ct);
    Task<Result<ManagedBook>> GetAsync(Guid id, CancellationToken ct);
    Task<Result> UpdateAsync(Guid actorId, Guid id, UpdateBookRequest request, CancellationToken ct);
    Task<Result> SetCoverAsync(Guid id, Stream image, long size, CancellationToken ct);
    Task<Result> DeleteAsync(Guid actorId, Guid id, CancellationToken ct);
}

public sealed class BookCatalogService(IBookRepository repository) : IBookCatalogService
{
    public Task<PagedResult<BookListItem>> SearchAsync(BookListQuery query, CancellationToken ct) =>
        repository.SearchPublicAsync(query, ct);

    public async Task<Result<BookDetails>> GetAsync(string slug, CancellationToken ct) =>
        await repository.GetPublicAsync(slug, ct) is { } book ? book : Errors.Books.NotFound;

    public Task<BookFilters> GetFiltersAsync(CancellationToken ct) => repository.GetFiltersAsync(ct);
}

public sealed class BookManagementService(
    IBookRepository repository,
    ICategoryRepository categories,
    IAuthorRepository authors,
    IUnitOfWork unitOfWork,
    IImageStore images,
    TimeProvider clock,
    ILogger<BookManagementService> logger) : IBookManagementService
{
    public static readonly ImageSpec Cover = new(StorageFolders.Covers, 640, 960, ImageFit.Contain);

    public Task<PagedResult<ManagedBookListItem>> SearchAsync(ManagedBookListQuery query, CancellationToken ct) =>
        repository.SearchAllAsync(query, ct);

    public async Task<Result<ManagedBook>> GetAsync(Guid id, CancellationToken ct) =>
        await repository.GetManagedAsync(id, ct) is { } book ? book : Errors.Books.NotFound;

    public async Task<Result> UpdateAsync(Guid actorId, Guid id, UpdateBookRequest request, CancellationToken ct)
    {
        var book = await repository.FindAsync(id, ct);
        if (book is null) return Errors.Books.NotFound;
        if (book.IsStale(request.RowVersion)) return Errors.Entities.Changed;
        if (!await categories.ExistsAsync(request.CategoryId, ct)) return Errors.Books.CategoryInvalid;
        if (!await authors.AllExistAsync(request.AuthorIds, ct)) return Errors.Books.AuthorsInvalid;

        book.Update(request.ToInfo());
        // Marks the book itself as modified, so a change of authors alone is also seen by the version check.
        book.UpdatedUtc = clock.GetUtcNow().UtcDateTime;
        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("User {ActorId} updated book {BookId}", actorId, id);
        return Result.Success();
    }

    public async Task<Result> SetCoverAsync(Guid id, Stream image, long size, CancellationToken ct)
    {
        var book = await repository.FindAsync(id, ct);
        if (book is null) return Errors.Books.NotFound;

        var saved = await images.SaveAsync(Cover, image, size, ct);
        if (!saved.IsSuccess) return saved.Error!;

        var previous = book.CoverKey;
        book.CoverKey = saved.Value;
        await unitOfWork.SaveChangesAsync(ct);
        images.Delete(Cover, previous);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(Guid actorId, Guid id, CancellationToken ct)
    {
        var book = await repository.FindAsync(id, ct);
        if (book is null) return Errors.Books.NotFound;

        book.Delete();
        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("User {ActorId} deleted book {BookId}", actorId, id);
        return Result.Success();
    }
}
