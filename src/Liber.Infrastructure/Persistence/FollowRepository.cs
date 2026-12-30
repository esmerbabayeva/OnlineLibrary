using Liber.Application.Follows;
using Microsoft.EntityFrameworkCore;

namespace Liber.Infrastructure.Persistence;

internal sealed class FollowRepository(LiberDbContext db) : IFollowRepository
{
    public Task<bool> ExistsAsync(Guid userId, Guid authorId, CancellationToken ct) =>
        db.AuthorFollows.AnyAsync(f => f.UserId == userId && f.AuthorId == authorId, ct);

    public Task AddAsync(Guid userId, Guid authorId, DateTime utcNow, CancellationToken ct) => db.Database.ExecuteSqlAsync($"""
        INSERT INTO AuthorFollows (UserId, AuthorId, CreatedUtc)
        SELECT {userId}, {authorId}, {utcNow}
        WHERE NOT EXISTS (SELECT 1 FROM AuthorFollows WITH (UPDLOCK, HOLDLOCK) WHERE UserId = {userId} AND AuthorId = {authorId})
        """, ct);

    public Task RemoveAsync(Guid userId, Guid authorId, CancellationToken ct) =>
        db.AuthorFollows.Where(f => f.UserId == userId && f.AuthorId == authorId).ExecuteDeleteAsync(ct);
}
