using Liber.Api.Common;
using Liber.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

[Route(Prefix + "avatars")]
[Tags("Fayllar")]
public sealed class AvatarsController(IFileStorage storage) : ApiController
{
    [HttpGet("{key}")]
    [ResponseCache(Duration = 31_536_000, Location = ResponseCacheLocation.Any)]
    [EndpointSummary("Profil şəkli")]
    [ProducesResponseType<FileStreamResult>(StatusCodes.Status200OK, "image/webp")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public IActionResult Get(string key) =>
        storage.OpenRead(StorageFolders.Avatars, key) is { } stream
            ? File(stream, "image/webp")
            : Errors.Files.NotFound.ToProblem();
}
