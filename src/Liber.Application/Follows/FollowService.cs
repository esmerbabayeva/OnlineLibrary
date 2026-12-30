using Liber.Application.Authors;
using Liber.Application.Common;

namespace Liber.Application.Follows;

public sealed record FollowState(bool IsFollowing);

public interface IFollowRepository
{
    Task<bool> ExistsAsync(Guid userId, Guid authorId, CancellationToken ct);

    /// <summary>Does nothing when the reader already follows the author.</summary>
    Task AddAsync(Guid userId, Guid authorId, DateTime utcNow, CancellationToken ct);
    Task RemoveAsync(Guid userId, Guid authorId, CancellationToken ct);
}

public interface IFollowService
{
    Task<PagedResult<AuthorListItem>> SearchAsync(Guid userId, AuthorListQuery query, CancellationToken ct);
    Task<FollowState> GetAsync(Guid userId, Guid authorId, CancellationToken ct);
    Task<Result> FollowAsync(Guid userId, Guid authorId, CancellationToken ct);
    Task<Result> UnfollowAsync(Guid userId, Guid authorId, CancellationToken ct);
}

public sealed class FollowService(IFollowRepository follows, IAuthorRepository authors, TimeProvider clock) : IFollowService
{
    public Task<PagedResult<AuthorListItem>> SearchAsync(Guid userId, AuthorListQuery query, CancellationToken ct) =>
        authors.SearchFollowedAsync(userId, query, ct);

    public async Task<FollowState> GetAsync(Guid userId, Guid authorId, CancellationToken ct) => new(await follows.ExistsAsync(userId, authorId, ct));

    public async Task<Result> FollowAsync(Guid userId, Guid authorId, CancellationToken ct)
    {
        if (!await authors.IsPublicAsync(authorId, ct)) return Errors.Authors.NotFound;
        await follows.AddAsync(userId, authorId, clock.GetUtcNow().UtcDateTime, ct);
        return Result.Success();
    }

    public async Task<Result> UnfollowAsync(Guid userId, Guid authorId, CancellationToken ct)
    {
        await follows.RemoveAsync(userId, authorId, ct);
        return Result.Success();
    }
}
