using Liber.Api.Common;
using Liber.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

/// <summary>
/// Keys are random and change with every upload, so a browser may keep an image for good. Shared caches may not:
/// the cover of a hidden book has to disappear.
/// </summary>
[Route(Prefix)]
[Tags("Şəkillər")]
[ResponseCache(Duration = 31_536_000, Location = ResponseCacheLocation.Client)]
[ProducesResponseType<FileStreamResult>(StatusCodes.Status200OK, "image/webp")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
public sealed class ImagesController(IFileStorage storage) : ApiController
{
    [HttpGet("avatars/{key}")]
    [EndpointSummary("Profil şəkli")]
    public IActionResult GetAvatar(string key) => Image(StorageFolders.Avatars, key);

    [HttpGet("covers/{key}")]
    [EndpointSummary("Kitabın üz qabığı")]
    public IActionResult GetCover(string key) => Image(StorageFolders.Covers, key);

    [HttpGet("author-photos/{key}")]
    [EndpointSummary("Müəllifin şəkli")]
    public IActionResult GetAuthorPhoto(string key) => Image(StorageFolders.AuthorPhotos, key);

    private IActionResult Image(string folder, string key)
    {
        if (storage.OpenRead(folder, key) is { } stream) return File(stream, "image/webp");

        Response.Headers.CacheControl = "no-store";
        return Errors.Files.NotFound.ToProblem();
    }
}
