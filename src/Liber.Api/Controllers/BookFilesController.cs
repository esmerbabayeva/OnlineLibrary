using Liber.Api.Common;
using Liber.Application.Books;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Liber.Api.Controllers;

[Authorize]
[Route(Prefix + "books/{id:guid}/pdf")]
[Tags("Kitab faylları")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
public sealed class BookFilesController(IBookFileService service) : ApiController
{
    [HttpGet]
    [EndpointSummary("Kitabın PDF faylı")]
    [EndpointDescription("Təsdiqlənmiş kitabı daxil olmuş hər kəs açır. Gözləyən, rədd edilmiş və gizlədilmiş kitabı yalnız onu yükləyən, menecer və admin açır, başqasına 404 qaytarılır.")]
    [ProducesResponseType<FileStreamResult>(StatusCodes.Status200OK, "application/pdf")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var result = await service.OpenAsync(id, CurrentUserId, IsStaff, ct);
        if (!result.IsSuccess) return result.Error!.ToProblem();

        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(result.Value, "application/pdf", enableRangeProcessing: true);
    }
}
