using Liber.Application.Common;
using Liber.Application.Images;
using Liber.Domain.Catalog;
using Liber.Domain.Common;
using Microsoft.Extensions.Logging;

namespace Liber.Application.Authors;

public interface IAuthorRepository
{
    Task<PagedResult<AuthorListItem>> SearchAsync(AuthorListQuery query, bool publicOnly, CancellationToken ct);
    Task<PagedResult<AuthorListItem>> SearchFollowedAsync(Guid userId, AuthorListQuery query, CancellationToken ct);
    Task<AuthorDto?> GetBySlugAsync(string slug, CancellationToken ct);
    Task<bool> IsPublicAsync(Guid id, CancellationToken ct);
    Task<AuthorDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Author?> FindAsync(Guid id, CancellationToken ct);
    Task<bool> AllExistAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);

    /// <summary>True when every id is an approved author or is already on the book being edited.</summary>
    Task<bool> AllSelectableAsync(IReadOnlyCollection<Guid> ids, IReadOnlyCollection<Guid> alreadyLinked, CancellationToken ct);
    Task<Guid?> FindIdByNameAsync(string searchName, CancellationToken ct);
    Task<IReadOnlyList<Author>> FindSuggestionsAsync(IReadOnlyCollection<Guid> ids, bool unusedOnly, CancellationToken ct);
    Task<bool> HasBooksAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyCollection<string>> SlugsStartingWithAsync(string slug, CancellationToken ct);
    void Add(Author author);
}

public interface IAuthorService
{
    Task<PagedResult<AuthorListItem>> SearchAsync(AuthorListQuery query, bool publicOnly, CancellationToken ct);
    Task<Result<AuthorDto>> GetBySlugAsync(string slug, CancellationToken ct);
    Task<Result<AuthorDto>> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Result<Guid>> CreateAsync(SaveAuthorRequest request, CancellationToken ct);
    Task<Result> UpdateAsync(Guid id, SaveAuthorRequest request, CancellationToken ct);
    Task<Result> SetPhotoAsync(Guid id, Stream image, long size, CancellationToken ct);
    Task<Result> RemovePhotoAsync(Guid id, CancellationToken ct);
    Task<Result> DeleteAsync(Guid actorId, Guid id, CancellationToken ct);
}

public sealed class AuthorService(
    IAuthorRepository repository, IUnitOfWork unitOfWork, IImageStore images, ILogger<AuthorService> logger) : IAuthorService
{
    private static readonly ImageSpec Photo = new(StorageFolders.AuthorPhotos, 480, 600, ImageFit.Cover);

    public Task<PagedResult<AuthorListItem>> SearchAsync(AuthorListQuery query, bool publicOnly, CancellationToken ct) =>
        repository.SearchAsync(query, publicOnly, ct);

    public async Task<Result<AuthorDto>> GetBySlugAsync(string slug, CancellationToken ct) =>
        await repository.GetBySlugAsync(slug, ct) is { } author ? author : Errors.Authors.NotFound;

    public async Task<Result<AuthorDto>> GetByIdAsync(Guid id, CancellationToken ct) =>
        await repository.GetByIdAsync(id, ct) is { } author ? author : Errors.Authors.NotFound;

    public async Task<Result<Guid>> CreateAsync(SaveAuthorRequest request, CancellationToken ct)
    {
        var info = request.ToInfo();
        var slug = Slug.Create(info.FullName, "muellif");
        var author = new Author(Slug.MakeUnique(slug, await repository.SlugsStartingWithAsync(slug, ct)), info, isApproved: true);
        repository.Add(author);
        await unitOfWork.SaveChangesAsync(ct);
        return author.Id;
    }

    public async Task<Result> UpdateAsync(Guid id, SaveAuthorRequest request, CancellationToken ct)
    {
        var author = await repository.FindAsync(id, ct);
        if (author is null) return Errors.Authors.NotFound;
        if (author.IsStale(request.RowVersion)) return Errors.Entities.Changed;

        author.Update(request.ToInfo());
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> SetPhotoAsync(Guid id, Stream image, long size, CancellationToken ct)
    {
        var author = await repository.FindAsync(id, ct);
        if (author is null) return Errors.Authors.NotFound;

        var saved = await images.SaveAsync(Photo, image, size, ct);
        if (!saved.IsSuccess) return saved.Error!;
        await ReplacePhotoAsync(author, saved.Value, ct);
        return Result.Success();
    }

    public async Task<Result> RemovePhotoAsync(Guid id, CancellationToken ct)
    {
        var author = await repository.FindAsync(id, ct);
        if (author is null) return Errors.Authors.NotFound;
        await ReplacePhotoAsync(author, null, ct);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(Guid actorId, Guid id, CancellationToken ct)
    {
        var author = await repository.FindAsync(id, ct);
        if (author is null) return Errors.Authors.NotFound;
        if (await repository.HasBooksAsync(id, ct)) return Errors.Authors.HasBooks;

        author.Delete();
        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("User {ActorId} deleted author {AuthorId}", actorId, id);
        return Result.Success();
    }

    private async Task ReplacePhotoAsync(Author author, string? key, CancellationToken ct)
    {
        var previous = author.PhotoKey;
        author.PhotoKey = key;
        await unitOfWork.SaveChangesAsync(ct);
        images.Delete(Photo, previous);
    }
}
