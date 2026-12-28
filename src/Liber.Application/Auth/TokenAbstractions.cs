using Liber.Domain.Users;

namespace Liber.Application.Auth;

public interface ITokenService
{
    (string Token, DateTime ExpiresUtc) CreateAccessToken(AppUser user, string role);
    (string Token, RefreshToken Entity) CreateRefreshToken(Guid userId);
    string HashRefreshToken(string token);
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> FindByHashAsync(string hash, CancellationToken ct);
    void Add(RefreshToken token);
    Task RevokeAllAsync(Guid userId, DateTime utcNow, CancellationToken ct);
    Task DeleteExpiredAsync(Guid userId, DateTime utcNow, CancellationToken ct);
}

public static class SecurityStampHasher
{
    public static string Hash(string stamp) => Convert.ToHexStringLower(
        System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(stamp)))[..32];
}

public sealed class ClientOptions
{
    public const string Section = "Client";
    public string BaseUrl { get; set; } = "http://localhost:5173";
}
