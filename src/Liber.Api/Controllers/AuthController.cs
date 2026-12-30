using Liber.Api.Common;
using Liber.Application.Auth;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Liber.Api.Controllers;

[Route(Prefix + "auth")]
[Tags("Hesab")]
public sealed class AuthController(IAuthService auth, ISessionService sessions, RefreshTokenCookie cookie) : ApiController
{
    [HttpPost("register")]
    [EnableRateLimiting(RateLimits.Auth)]
    [EndpointSummary("Qeydiyyat")]
    [EndpointDescription("Yeni istifadəçi yaradır və dərhal giriş edir. Refresh token HttpOnly cookie-də qaytarılır.")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        var result = await auth.RegisterAsync(request, ct);
        return result.IsSuccess ? cookie.Write(Response, result.Value) : result.Error!.ToProblem();
    }

    [HttpPost("login")]
    [EnableRateLimiting(RateLimits.Auth)]
    [EndpointSummary("Giriş")]
    [EndpointDescription("5 səhv cəhddən sonra hesab 15 dəqiqə kilidlənir.")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await auth.LoginAsync(request, ct);
        return result.IsSuccess ? cookie.Write(Response, result.Value) : result.Error!.ToProblem();
    }

    [HttpPost("refresh")]
    [EndpointSummary("Sessiyanı yenilə")]
    [EndpointDescription("Cookie-dəki refresh token ilə yeni access token verir. Cookie yoxdursa 204 qaytarır.")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken ct)
    {
        if (cookie.Read(Request) is not { } token) return NoContent();

        var result = await sessions.RefreshAsync(token, ct);
        if (result.IsSuccess) return cookie.Write(Response, result.Value);

        cookie.Clear(Response);
        return result.Error!.ToProblem();
    }

    [HttpPost("logout")]
    [EndpointSummary("Çıxış")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        if (cookie.Read(Request) is { } token) await sessions.EndAsync(token, ct);
        cookie.Clear(Response);
        return NoContent();
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting(RateLimits.Auth)]
    [EndpointSummary("Şifrə yeniləmə linki istə")]
    [EndpointDescription("Hesabın olub-olmadığını bildirmir, həmişə 204 qaytarır. Bir hesaba saatda ən çoxu 3 məktub gedir.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct)
    {
        await auth.RequestPasswordResetAsync(request, ct);
        return NoContent();
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting(RateLimits.Auth)]
    [EndpointSummary("Linklə yeni şifrə təyin et")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken ct) =>
        ToResponse(await auth.ResetPasswordAsync(request, ct));
}
