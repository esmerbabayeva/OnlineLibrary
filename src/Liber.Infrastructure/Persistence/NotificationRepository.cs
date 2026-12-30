using Liber.Application.Common;
using Liber.Application.Notifications;
using Liber.Domain.Community;
using Microsoft.EntityFrameworkCore;

namespace Liber.Infrastructure.Persistence;

internal sealed class NotificationRepository(LiberDbContext db) : INotificationRepository
{
    public Task<PagedResult<NotificationItem>> SearchAsync(Guid userId, NotificationListQuery query, CancellationToken ct) =>
        db.Notifications.AsNoTracking().Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedUtc).ThenBy(n => n.Id)
            .Select(n => new NotificationItem(
                n.Id, n.Type, n.Title, n.BookSlug, n.BookId, n.AuthorName, n.Reason, n.CreatedUtc, n.ReadUtc != null))
            .ToPageAsync(query, ct);

    public Task<int> CountUnreadAsync(Guid userId, CancellationToken ct) =>
        db.Notifications.CountAsync(n => n.UserId == userId && n.ReadUtc == null, ct);

    public Task MarkReadAsync(Guid userId, Guid? id, DateTime utcNow, CancellationToken ct) =>
        db.Notifications.Where(n => n.UserId == userId && n.ReadUtc == null && (id == null || n.Id == id))
            .ExecuteUpdateAsync(set => set.SetProperty(n => n.ReadUtc, utcNow), ct);

    public async Task<IReadOnlyList<Follower>> GetFollowersAsync(IReadOnlyList<Guid> authorIds, CancellationToken ct)
    {
        var follows = await db.AuthorFollows.Where(f => authorIds.Contains(f.AuthorId))
            .Join(db.Users.Where(u => !u.IsBlocked), f => f.UserId, u => u.Id, (follow, _) => follow)
            .Join(db.Authors, f => f.AuthorId, a => a.Id, (follow, author) => new { follow.UserId, follow.AuthorId, author.FullName })
            .ToListAsync(ct);
        var order = authorIds.Index().ToDictionary(x => x.Item, x => x.Index);
        return follows.GroupBy(f => f.UserId).Select(own => new Follower(own.Key, own.MinBy(f => order[f.AuthorId])!.FullName)).ToList();
    }

    public void Add(Notification notification) => db.Notifications.Add(notification);
}
