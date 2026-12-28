using Liber.Application.Auth;
using Liber.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Liber.Infrastructure.Persistence;

internal sealed class RefreshTokenRepository(LiberDbContext db) : IRefreshTokenRepository
{
    public Task<RefreshToken?> FindByHashAsync(string hash, CancellationToken ct) =>
        db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, ct);

    public void Add(RefreshToken token) => db.RefreshTokens.Add(token);

    // Clearing ReplacedByTokenId also closes the grace window of tokens rotated moments ago.
    public Task RevokeAllAsync(Guid userId, DateTime utcNow, CancellationToken ct) =>
        db.RefreshTokens
            .Where(t => t.UserId == userId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.RevokedUtc, t => t.RevokedUtc ?? utcNow)
                .SetProperty(t => t.ReplacedByTokenId, (Guid?)null), ct);

    public Task DeleteExpiredAsync(Guid userId, DateTime utcNow, CancellationToken ct) =>
        db.RefreshTokens.Where(t => t.UserId == userId && t.ExpiresUtc <= utcNow).ExecuteDeleteAsync(ct);
}
