using FluentValidation;
using Liber.Application.Common;
using Liber.Domain.Community;

namespace Liber.Application.Notifications;

public sealed record NotificationItem(
    Guid Id, NotificationType Type, string Title, string? BookSlug, Guid? BookId, string? AuthorName, string? Reason, DateTime CreatedUtc, bool IsRead);

public sealed record UnreadCount(int Count);

public sealed record NotificationListQuery(int Page = 1, int PageSize = 20) : IPagedQuery
{
    string? IPagedQuery.Search => null;
}

public sealed class NotificationListQueryValidator : AbstractValidator<NotificationListQuery>
{
    public NotificationListQueryValidator() => this.AddPaging();
}

public sealed record Follower(Guid UserId, string AuthorName);

public interface INotificationRepository
{
    Task<PagedResult<NotificationItem>> SearchAsync(Guid userId, NotificationListQuery query, CancellationToken ct);
    Task<int> CountUnreadAsync(Guid userId, CancellationToken ct);

    /// <summary>Marks one notification, or all of them when no id is given.</summary>
    Task MarkReadAsync(Guid userId, Guid? id, DateTime utcNow, CancellationToken ct);

    /// <summary>Everyone who follows at least one of the authors, once, with the first author they follow.</summary>
    Task<IReadOnlyList<Follower>> GetFollowersAsync(IReadOnlyList<Guid> authorIds, CancellationToken ct);

    /// <summary>The notification is saved together with the change it is about.</summary>
    void Add(Notification notification);
}

public interface INotificationService
{
    Task<PagedResult<NotificationItem>> SearchAsync(Guid userId, NotificationListQuery query, CancellationToken ct);
    Task<UnreadCount> CountUnreadAsync(Guid userId, CancellationToken ct);
    Task MarkReadAsync(Guid userId, Guid? id, CancellationToken ct);
}

public sealed class NotificationService(INotificationRepository repository, TimeProvider clock) : INotificationService
{
    public Task<PagedResult<NotificationItem>> SearchAsync(Guid userId, NotificationListQuery query, CancellationToken ct) =>
        repository.SearchAsync(userId, query, ct);

    public async Task<UnreadCount> CountUnreadAsync(Guid userId, CancellationToken ct) => new(await repository.CountUnreadAsync(userId, ct));

    public Task MarkReadAsync(Guid userId, Guid? id, CancellationToken ct) =>
        repository.MarkReadAsync(userId, id, clock.GetUtcNow().UtcDateTime, ct);
}
