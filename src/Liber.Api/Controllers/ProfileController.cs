using System.ComponentModel.DataAnnotations;
using Liber.Api.Common;
using Liber.Application.Auth;
using Liber.Application.Profile;
using Liber.Application.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Liber.Api.Controllers;

[Authorize]
[Route(Prefix + "me")]
[Tags("Profil")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class ProfileController(IProfileService profile, RefreshTokenCookie cookie) : ApiController
{
    [HttpGet]
    [EndpointSummary("Mənim profilim")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDto>> Get(CancellationToken ct) => ToResponse(await profile.GetAsync(CurrentUserId, ct));

    [HttpPut]
    [EndpointSummary("Adı dəyiş")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserDto>> Update(UpdateProfileRequest request, CancellationToken ct) =>
        ToResponse(await profile.UpdateAsync(CurrentUserId, request, ct));

    [HttpPut("language")]
    [EndpointSummary("Email dilini dəyiş")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<UserDto>> UpdateLanguage(UpdateLanguageRequest request, CancellationToken ct) =>
        ToResponse(await profile.UpdateLanguageAsync(CurrentUserId, request, ct));

    [HttpPut("password")]
    [EnableRateLimiting(RateLimits.PasswordChanges)]
    [EndpointSummary("Şifrəni dəyiş")]
    [EndpointDescription("Digər cihazlardakı sessiyaları bağlayır və bu cihaz üçün yeni token qaytarır.")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
    {
        var result = await profile.ChangePasswordAsync(CurrentUserId, request, ct);
        return result.IsSuccess ? cookie.Write(Response, result.Value) : result.Error!.ToProblem();
    }

    [HttpPut("avatar")]
    [EnableRateLimiting(RateLimits.Uploads)]
    [MaxRequestSize(ImageRequestLimit)]
    [EndpointSummary("Profil şəklini yüklə")]
    [EndpointDescription("JPG, PNG və ya WebP, maksimum 5 MB.")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<UserDto>> SetAvatar([Required] IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return ToResponse(await profile.SetAvatarAsync(CurrentUserId, stream, file.Length, ct));
    }

    [HttpDelete("avatar")]
    [EndpointSummary("Profil şəklini sil")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserDto>> RemoveAvatar(CancellationToken ct) =>
        ToResponse(await profile.RemoveAvatarAsync(CurrentUserId, ct));
}
