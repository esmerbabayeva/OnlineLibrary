using Liber.Application.Books;
using Liber.Application.Common;
using Liber.Application.Notifications;
using Liber.Domain.Community;
using Microsoft.Extensions.Logging;

namespace Liber.Application.Requests;

public interface IBookRequestRepository
{
    /// <summary>What all readers still wait for, the newest first. Says nothing about who asked.</summary>
    Task<PagedResult<BookRequestItem>> SearchOpenAsync(BookRequestListQuery query, CancellationToken ct);
    Task<PagedResult<BookRequestItem>> SearchOwnAsync(Guid userId, BookRequestListQuery query, CancellationToken ct);
    Task<PagedResult<BookRequestItem>> SearchAllAsync(ManagedBookRequestQuery query, CancellationToken ct);
    Task<IReadOnlyList<string>> GetOpenKeysAsync(Guid userId, CancellationToken ct);
    Task<BookRequest?> FindAsync(Guid id, CancellationToken ct);
    void Add(BookRequest request);
    Task<bool> RemoveOpenAsync(Guid userId, Guid id, CancellationToken ct);
}

public interface IBookRequestService
{
    Task<PagedResult<BookRequestItem>> SearchOpenAsync(BookRequestListQuery query, CancellationToken ct);
    Task<PagedResult<BookRequestItem>> SearchOwnAsync(Guid userId, BookRequestListQuery query, CancellationToken ct);
    Task<PagedResult<BookRequestItem>> SearchAllAsync(ManagedBookRequestQuery query, CancellationToken ct);
    Task<Result> CreateAsync(Guid userId, CreateBookRequest request, CancellationToken ct);
    Task<Result> WithdrawAsync(Guid userId, Guid id, CancellationToken ct);
    Task<Result> FulfillAsync(Guid actorId, Guid id, FulfillBookRequest request, CancellationToken ct);
    Task<Result> DeclineAsync(Guid actorId, Guid id, DeclineBookRequest request, CancellationToken ct);
}

public sealed class BookRequestService(
    IBookRequestRepository requests,
    IBookRepository books,
    INotificationRepository notifications,
    INotificationMailer mailer,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<BookRequestService> logger) : IBookRequestService
{
    private DateTime UtcNow => clock.GetUtcNow().UtcDateTime;

    public Task<PagedResult<BookRequestItem>> SearchOpenAsync(BookRequestListQuery query, CancellationToken ct) => requests.SearchOpenAsync(query, ct);

    public Task<PagedResult<BookRequestItem>> SearchOwnAsync(Guid userId, BookRequestListQuery query, CancellationToken ct) =>
        requests.SearchOwnAsync(userId, query, ct);

    public Task<PagedResult<BookRequestItem>> SearchAllAsync(ManagedBookRequestQuery query, CancellationToken ct) => requests.SearchAllAsync(query, ct);

    public async Task<Result> CreateAsync(Guid userId, CreateBookRequest request, CancellationToken ct)
    {
        var wanted = new BookRequest(userId, request.Title.Trim(), request.AuthorName.NullIfBlank(), request.Note.NullIfBlank());
        var open = await requests.GetOpenKeysAsync(userId, ct);
        if (open.Contains(wanted.SearchKey)) return Errors.Requests.AlreadySent;
        if (open.Count >= BookRequest.MaxOpenPerReader) return Errors.Requests.TooMany;

        requests.Add(wanted);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    public async Task<Result> WithdrawAsync(Guid userId, Guid id, CancellationToken ct) =>
        await requests.RemoveOpenAsync(userId, id, ct) ? Result.Success() : Errors.Requests.NotFound;

    public async Task<Result> FulfillAsync(Guid actorId, Guid id, FulfillBookRequest request, CancellationToken ct)
    {
        var slug = await books.GetPublicSlugAsync(request.BookId, ct);
        if (slug is null) return Errors.Books.NotFound;
        return await AnswerAsync(actorId, id, slug, wanted => wanted.Fulfill(request.BookId, actorId, UtcNow), ct);
    }

    public Task<Result> DeclineAsync(Guid actorId, Guid id, DeclineBookRequest request, CancellationToken ct) =>
        AnswerAsync(actorId, id, null, wanted => wanted.Decline(request.Reason.Trim(), actorId, UtcNow), ct);

    private async Task<Result> AnswerAsync(Guid actorId, Guid id, string? bookSlug, Action<BookRequest> answer, CancellationToken ct)
    {
        var request = await requests.FindAsync(id, ct);
        if (request is null) return Errors.Requests.NotFound;
        if (request.Status is not BookRequestStatus.Open) return Errors.Requests.AlreadyAnswered;

        answer(request);
        var notification = Notification.RequestAnswered(request, bookSlug, UtcNow);
        notifications.Add(notification);
        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("User {ActorId} answered book request {RequestId} as {Status}", actorId, id, request.Status);
        await mailer.SendAsync(notification);
        return Result.Success();
    }
}
