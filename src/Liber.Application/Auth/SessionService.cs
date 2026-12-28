using Liber.Application.Common;
using Liber.Application.Users;
using Liber.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Liber.Application.Auth;

public interface ISessionService
{
    Task<AuthSession> StartAsync(AppUser user, CancellationToken ct);
    Task<Result<AuthSession>> RefreshAsync(string refreshToken, CancellationToken ct);
    Task EndAsync(string refreshToken, CancellationToken ct);
    Task RevokeAllAsync(Guid userId, CancellationToken ct);
    Task<bool> IsAccessTokenValidAsync(Guid userId, string stampHash);
    void InvalidateCache(Guid userId);
}

public sealed class SessionService(
    UserManager<AppUser> users,
    ITokenService tokens,
    IRefreshTokenRepository repository,
    IUnitOfWork unitOfWork,
    IMemoryCache cache,
    TimeProvider clock,
    ILogger<SessionService> logger) : ISessionService
{
    private static readonly TimeSpan StampCacheDuration = TimeSpan.FromMinutes(1);

    private DateTime UtcNow => clock.GetUtcNow().UtcDateTime;

    public async Task<AuthSession> StartAsync(AppUser user, CancellationToken ct)
    {
        await repository.DeleteExpiredAsync(user.Id, UtcNow, ct);
        var (session, _) = await IssueAsync(user);
        await unitOfWork.SaveChangesAsync(ct);
        return session;
    }

    public async Task<Result<AuthSession>> RefreshAsync(string refreshToken, CancellationToken ct)
    {
        var current = await repository.FindByHashAsync(tokens.HashRefreshToken(refreshToken), ct);
        if (current is null) return Errors.Auth.SessionExpired;

        var state = current.GetState(UtcNow);
        if (state is RefreshTokenState.Reused)
        {
            logger.LogWarning("Refresh token reuse detected for user {UserId}", current.UserId);
            await repository.RevokeAllAsync(current.UserId, UtcNow, ct);
        }

        if (state is not (RefreshTokenState.Active or RefreshTokenState.JustRotated)) return Errors.Auth.SessionExpired;

        var user = await users.FindByIdAsync(current.UserId.ToString());
        if (user is null || user.IsBlocked) return Errors.Auth.SessionExpired;

        var (session, next) = await IssueAsync(user);
        current.ReplaceWith(next, UtcNow);
        await unitOfWork.SaveChangesAsync(ct);
        return session;
    }

    public async Task EndAsync(string refreshToken, CancellationToken ct)
    {
        var token = await repository.FindByHashAsync(tokens.HashRefreshToken(refreshToken), ct);
        if (token is null) return;
        token.Revoke(UtcNow);
        await unitOfWork.SaveChangesAsync(ct);
    }

    public Task RevokeAllAsync(Guid userId, CancellationToken ct) => repository.RevokeAllAsync(userId, UtcNow, ct);

    public async Task<bool> IsAccessTokenValidAsync(Guid userId, string stampHash)
    {
        var current = await cache.GetOrCreateAsync(CacheKey(userId), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = StampCacheDuration;
            var user = await users.FindByIdAsync(userId.ToString());
            return user is null || user.IsBlocked ? null : SecurityStampHasher.Hash(user.SecurityStamp!);
        });

        return current is not null && current == stampHash;
    }

    public void InvalidateCache(Guid userId) => cache.Remove(CacheKey(userId));

    private async Task<(AuthSession Session, RefreshToken Entity)> IssueAsync(AppUser user)
    {
        var role = (await users.GetRolesAsync(user)).Single();
        var (accessToken, expiresUtc) = tokens.CreateAccessToken(user, role);
        var (refreshToken, entity) = tokens.CreateRefreshToken(user.Id);
        repository.Add(entity);
        var response = new AuthResponse(accessToken, expiresUtc, UserDto.From(user, role));
        return (new AuthSession(response, refreshToken, entity.ExpiresUtc), entity);
    }

    private static string CacheKey(Guid userId) => $"stamp:{userId}";
}
