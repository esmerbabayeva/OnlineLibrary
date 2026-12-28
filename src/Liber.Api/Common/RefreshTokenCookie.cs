using Liber.Application.Auth;

namespace Liber.Api.Common;

public sealed class RefreshTokenCookie(IHostEnvironment environment)
{
    private const string Name = "liber_refresh";
    private const string Path = "/api/v1";

    public string? Read(HttpRequest request) => request.Cookies[Name] is { Length: > 0 } value ? value : null;

    public AuthResponse Write(HttpResponse response, AuthSession session)
    {
        response.Cookies.Append(Name, session.RefreshToken, Options(session.RefreshTokenExpiresUtc));
        return session.Response;
    }

    public void Clear(HttpResponse response) => response.Cookies.Delete(Name, Options(null));

    private CookieOptions Options(DateTime? expiresUtc) => new()
    {
        HttpOnly = true,
        Secure = !environment.IsDevelopment(),
        SameSite = SameSiteMode.Strict,
        Path = Path,
        Expires = expiresUtc
    };
}
