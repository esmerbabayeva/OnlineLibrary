using Liber.Application.Authors;
using Liber.Application.Categories;
using Liber.Application.Common;
using Liber.Application.Files;
using Liber.Application.Images;
using Liber.Application.Notifications;
using Liber.Application.Uploads;
using Liber.Domain.Catalog;
using Liber.Domain.Community;
using Microsoft.Extensions.Logging;

namespace Liber.Application.Books;

public interface IBookRepository
{
    Task<PagedResult<BookListItem>> SearchPublicAsync(BookListQuery query, CancellationToken ct);
    Task<BookDetails?> GetPublicAsync(string slug, CancellationToken ct);
    Task<BookFilters> GetFiltersAsync(CancellationToken ct);
    Task<PagedResult<ManagedBookListItem>> SearchAllAsync(ManagedBookListQuery query, CancellationToken ct);
    Task<ManagedBook?> GetManagedAsync(Guid id, CancellationToken ct);
    Task<PagedResult<UploadListItem>> SearchUploadsAsync(Guid userId, UploadListQuery query, CancellationToken ct);
    Task<UploadDetails?> GetUploadAsync(Guid userId, Guid id, CancellationToken ct);
    Task<bool> IsPublicAsync(Guid id, CancellationToken ct);
    Task<string?> GetPublicSlugAsync(Guid id, CancellationToken ct);

    /// <summary>True when another book that is published or waiting for review has the same file.</summary>
    Task<bool> IsPdfTakenAsync(string sha256, Guid? exceptId, CancellationToken ct);
    /// <summary>The books of one uploader that wait for review or were rejected.</summary>
    Task<int> CountUnpublishedAsync(Guid uploaderId, CancellationToken ct);
    Task<int?> GetPublicPageCountAsync(Guid id, CancellationToken ct);
    Task<StoredPdf?> GetReadablePdfAsync(Guid id, Guid userId, bool isStaff, CancellationToken ct);
    Task CountDownloadAsync(Guid id, Guid userId, DateTime utcNow, CancellationToken ct);
    Task<Book?> FindAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyCollection<string>> SlugsStartingWithAsync(string slug, CancellationToken ct);
    void Add(Book book);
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
    Task<Result> ApproveAsync(Guid actorId, Guid id, ApproveBookRequest request, CancellationToken ct);
    Task<Result> RejectAsync(Guid actorId, Guid id, RejectBookRequest request, CancellationToken ct);
    Task<Result> HideAsync(Guid actorId, Guid id, HideBookRequest request, CancellationToken ct);
    Task<Result> UnhideAsync(Guid actorId, Guid id, CancellationToken ct);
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
    IAuthorSuggestions suggestions,
    IUnitOfWork unitOfWork,
    IImageStore images,
    INotificationRepository notifications,
    INotificationMailer mailer,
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

        book.Update(request.ToInfo(request.AuthorIds));
        // A published book must not show an author whose page is still closed.
        if (book.Status is BookStatus.Approved) await suggestions.ApproveAsync(request.AuthorIds, ct);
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

    public Task<Result> ApproveAsync(Guid actorId, Guid id, ApproveBookRequest request, CancellationToken ct) =>
        ReviewAsync(id, request.RowVersion, async book =>
        {
            var now = clock.GetUtcNow().UtcDateTime;
            var authorIds = book.Authors.OrderBy(link => link.SortOrder).Select(link => link.AuthorId).ToList();
            book.Approve(actorId, now);
            await suggestions.ApproveAsync(authorIds, ct);
            // The uploader hears about the approval itself.
            foreach (var follower in (await notifications.GetFollowersAsync(authorIds, ct)).Where(f => f.UserId != book.UploadedById))
                notifications.Add(Notification.NewBook(follower.UserId, book, follower.AuthorName, now));
            logger.LogInformation("User {ActorId} approved book {BookId}", actorId, id);
            return Notification.BookApproved(book, now);
        }, ct);

    public Task<Result> RejectAsync(Guid actorId, Guid id, RejectBookRequest request, CancellationToken ct) =>
        ReviewAsync(id, request.RowVersion, book =>
        {
            var now = clock.GetUtcNow().UtcDateTime;
            book.Reject(actorId, request.Reason.Trim(), now);
            logger.LogInformation("User {ActorId} rejected book {BookId}", actorId, id);
            return Task.FromResult(Notification.BookRejected(book, now));
        }, ct);

    public async Task<Result> HideAsync(Guid actorId, Guid id, HideBookRequest request, CancellationToken ct)
    {
        var book = await repository.FindAsync(id, ct);
        if (book is null) return Errors.Books.NotFound;
        if (!book.CanBeHidden) return Errors.Books.NotPublished;

        book.Hide(actorId, request.Reason.Trim(), clock.GetUtcNow().UtcDateTime);
        await SaveWithdrawnAsync(book, ct);
        logger.LogInformation("User {ActorId} hid book {BookId}", actorId, id);
        return Result.Success();
    }

    public async Task<Result> UnhideAsync(Guid actorId, Guid id, CancellationToken ct)
    {
        var book = await repository.FindAsync(id, ct);
        if (book is null) return Errors.Books.NotFound;
        if (!book.IsHidden) return Errors.Books.NotHidden;

        book.Unhide(actorId, clock.GetUtcNow().UtcDateTime);
        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("User {ActorId} made book {BookId} visible again", actorId, id);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(Guid actorId, Guid id, CancellationToken ct)
    {
        var book = await repository.FindAsync(id, ct);
        if (book is null) return Errors.Books.NotFound;

        book.Delete();
        await SaveWithdrawnAsync(book, ct);
        await suggestions.RemoveUnusedAsync(book.Authors.Select(link => link.AuthorId).ToList(), ct);
        logger.LogInformation("User {ActorId} deleted book {BookId}", actorId, id);
        return Result.Success();
    }

    /// <summary>A cover opens for everyone who knows its address, so a book taken away from readers gets a new one.</summary>
    private async Task SaveWithdrawnAsync(Book book, CancellationToken ct)
    {
        using var saved = new SavedFiles();
        var previous = book.CoverKey;
        if (await images.CopyAsync(Cover, previous, ct) is { } copy)
        {
            saved.Add(() => images.Delete(Cover, copy));
            book.CoverKey = copy;
        }

        await unitOfWork.SaveChangesAsync(ct);
        saved.Keep();
        if (book.CoverKey != previous) images.Delete(Cover, previous);
    }

    /// <summary>The version check makes sure the decision is about the very file and text that were on the reviewer's screen.</summary>
    private async Task<Result> ReviewAsync(Guid id, byte[] rowVersion, Func<Book, Task<Notification>> decide, CancellationToken ct)
    {
        var book = await repository.FindAsync(id, ct);
        if (book is null) return Errors.Books.NotFound;
        if (book.IsStale(rowVersion)) return Errors.Entities.Changed;
        if (book.Status is not BookStatus.Pending) return Errors.Books.NotPending;

        var notification = await decide(book);
        notifications.Add(notification);
        await unitOfWork.SaveChangesAsync(ct);
        await mailer.SendAsync(notification);
        return Result.Success();
    }
}
