using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Liber.Application.Auth;
using Liber.Domain.Users;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Liber.Infrastructure.Security;

public sealed class TokenService(IOptions<JwtOptions> options, TimeProvider clock) : ITokenService
{
    private readonly JwtOptions _options = options.Value;

    public (string Token, DateTime ExpiresUtc) CreateAccessToken(AppUser user, string role)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var expires = now.AddMinutes(_options.AccessTokenMinutes);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            SigningCredentials = new SigningCredentials(CreateKey(_options.Key), SecurityAlgorithms.HmacSha256),
            Claims = new Dictionary<string, object>
            {
                [LiberClaims.UserId] = user.Id.ToString(),
                [LiberClaims.Role] = role,
                [LiberClaims.Stamp] = SecurityStampHasher.Hash(user.SecurityStamp!)
            }
        });
        return (token, expires);
    }

    public (string Token, RefreshToken Entity) CreateRefreshToken(Guid userId)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(48));
        return (token, new RefreshToken
        {
            UserId = userId,
            TokenHash = HashRefreshToken(token),
            CreatedUtc = now,
            ExpiresUtc = now.AddDays(_options.RefreshTokenDays)
        });
    }

    public string HashRefreshToken(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public static SymmetricSecurityKey CreateKey(string key) => new(Encoding.UTF8.GetBytes(key));
}
